using System.Security.Cryptography;
using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Extensions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Common;
using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Gamification;
using EventMngt.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventMngt.Application.Features.Gamification;

public interface IGamificationService
{
    /// <summary>Adds points for a genuine action (not saved until the caller saves). Returns the points awarded (0 when capped, disabled or already awarded).</summary>
    Task<int> AwardAsync(Guid userId, string action, string reference, CancellationToken ct);
    Task<LevelInfoDto> MyLevelAsync(CancellationToken ct);
    Task<PagedResult<PointsEntryDto>> MyHistoryAsync(PageQuery query, CancellationToken ct);
    Task<IReadOnlyList<BadgeDto>> MyBadgesAsync(CancellationToken ct);
    Task<IReadOnlyList<RewardDto>> RewardsAsync(CancellationToken ct);
    Task<RedemptionDto> RedeemAsync(Guid rewardId, CancellationToken ct);
    Task<IReadOnlyList<RedemptionDto>> MyRedemptionsAsync(CancellationToken ct);
    // admin
    Task<IReadOnlyList<PointRuleDto>> RulesAsync(CancellationToken ct);
    Task<PointRuleDto> UpdateRuleAsync(Guid id, UpdatePointRuleRequest request, CancellationToken ct);
    Task<RewardDto> CreateRewardAsync(SaveRewardRequest request, CancellationToken ct);
    Task<RewardDto> UpdateRewardAsync(Guid id, SaveRewardRequest request, CancellationToken ct);
    Task DeleteRewardAsync(Guid id, string? reason, CancellationToken ct);
}

public sealed class GamificationService(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock)
    : ServiceBase(db, currentUser, clock), IGamificationService
{
    public async Task<int> AwardAsync(Guid userId, string action, string reference, CancellationToken ct)
    {
        var audience = await AudienceOfAsync(userId, ct);
        var rule = await Db.PointRules.FirstOrDefaultAsync(r => r.Key == action && r.Audience == audience && r.IsEnabled, ct);
        if (rule is null || rule.Points <= 0) return 0;

        // Each (user, action, reference) earns once, so repeating an action earns nothing.
        var duplicate = await Db.PointsTransactions.AnyAsync(p => p.UserId == userId && p.Action == action && p.Reference == reference, ct)
            || Db.PointsTransactions.Local.Any(p => p.UserId == userId && p.Action == action && p.Reference == reference);
        if (duplicate) return 0;

        if (rule.DailyCap > 0)
        {
            var dayStart = Today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var today = await Db.PointsTransactions.CountAsync(p => p.UserId == userId && p.Action == action && p.CreatedAtUtc >= dayStart, ct);
            if (today >= rule.DailyCap) return 0;
        }

        Db.PointsTransactions.Add(new PointsTransaction { UserId = userId, Action = action, Reference = reference, Points = rule.Points, Label = rule.Label, CreatedAtUtc = UtcNow });
        return rule.Points;
    }

    public async Task<LevelInfoDto> MyLevelAsync(CancellationToken ct)
    {
        var userId = CurrentUser.RequireUserId();
        var audience = await AudienceOfAsync(userId, ct);
        var lifetime = await Db.PointsTransactions.Where(p => p.UserId == userId && p.Points > 0).SumAsync(p => (int?)p.Points, ct) ?? 0;
        var balance = await Db.PointsTransactions.Where(p => p.UserId == userId).SumAsync(p => (int?)p.Points, ct) ?? 0;
        var levels = await Db.Levels.Where(l => l.Audience == audience).OrderBy(l => l.MinPoints).ToListAsync(ct);
        if (levels.Count == 0) return new LevelInfoDto("Member", 0, null, lifetime, balance, null, 0, 100);

        var index = Math.Max(0, levels.FindLastIndex(l => lifetime >= l.MinPoints));
        var current = levels[index];
        var next = index + 1 < levels.Count ? levels[index + 1] : null;
        var progress = next is null ? 100 : (int)Math.Round(100.0 * (lifetime - current.MinPoints) / Math.Max(1, next.MinPoints - current.MinPoints));
        return new LevelInfoDto(current.Name, index, current.Perk, lifetime, balance, next?.Name, next is null ? 0 : next.MinPoints - lifetime, Math.Clamp(progress, 0, 100));
    }

    public Task<PagedResult<PointsEntryDto>> MyHistoryAsync(PageQuery query, CancellationToken ct)
    {
        var userId = CurrentUser.RequireUserId();
        return Db.PointsTransactions.AsNoTracking().Where(p => p.UserId == userId).OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => new PointsEntryDto(p.Id, p.Action, p.Label, p.Points, p.CreatedAtUtc)).ToPagedAsync(query, ct);
    }

    public async Task<IReadOnlyList<BadgeDto>> MyBadgesAsync(CancellationToken ct)
    {
        var userId = CurrentUser.RequireUserId();
        var audience = await AudienceOfAsync(userId, ct);
        var earned = await Db.UserBadges.Where(b => b.UserId == userId).ToDictionaryAsync(b => b.BadgeId, b => b.CreatedAtUtc, ct);
        var badges = await Db.Badges.AsNoTracking().Where(b => b.Audience == audience).OrderBy(b => b.Name).ToListAsync(ct);
        return badges.Select(b => new BadgeDto(b.Id, b.Name, b.Description, b.Icon, earned.ContainsKey(b.Id), earned.TryGetValue(b.Id, out var at) ? at : null)).ToList();
    }

    public async Task<IReadOnlyList<RewardDto>> RewardsAsync(CancellationToken ct)
    {
        var query = Db.Rewards.AsNoTracking();
        if (!CurrentUser.IsAdmin)
        {
            var audience = await AudienceOfAsync(CurrentUser.RequireUserId(), ct);
            query = query.Where(r => r.Audience == audience && r.IsEnabled);
        }
        return await query.OrderBy(r => r.Cost).Select(r => ToDto(r)).ToListAsync(ct);
    }

    public async Task<RedemptionDto> RedeemAsync(Guid rewardId, CancellationToken ct)
    {
        var userId = CurrentUser.RequireUserId();
        var reward = await Db.Rewards.GetOrThrowAsync(rewardId, ct);
        var audience = await AudienceOfAsync(userId, ct);
        if (!reward.IsEnabled || reward.Audience != audience) throw new BusinessRuleException("This reward is not available.");
        if (reward.Stock <= 0) throw new BusinessRuleException("This reward is out of stock.");
        var balance = await Db.PointsTransactions.Where(p => p.UserId == userId).SumAsync(p => (int?)p.Points, ct) ?? 0;
        if (balance < reward.Cost) throw new BusinessRuleException($"You need {reward.Cost - balance} more points for this reward.");

        reward.Stock--;
        var redemption = new Redemption { UserId = userId, RewardId = reward.Id, Cost = reward.Cost, Code = $"VEL-{Convert.ToHexString(RandomNumberGenerator.GetBytes(4))}" };
        Db.Redemptions.Add(redemption);
        Db.PointsTransactions.Add(new PointsTransaction { UserId = userId, Action = "redeem", Reference = redemption.Id.ToString(), Points = -reward.Cost, Label = $"Redeemed: {reward.Title}", CreatedAtUtc = UtcNow });
        await Db.SaveChangesAsync(ct); // RowVersion on Reward stops two people taking the last item
        return new RedemptionDto(redemption.Id, reward.Id, reward.Title, redemption.Code, redemption.Cost, false, redemption.CreatedAtUtc);
    }

    public async Task<IReadOnlyList<RedemptionDto>> MyRedemptionsAsync(CancellationToken ct)
    {
        var userId = CurrentUser.RequireUserId();
        return await Db.Redemptions.AsNoTracking().Where(r => r.UserId == userId).OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new RedemptionDto(r.Id, r.RewardId, r.Reward.Title, r.Code, r.Cost, r.IsUsed, r.CreatedAtUtc)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<PointRuleDto>> RulesAsync(CancellationToken ct) =>
        await Db.PointRules.AsNoTracking().OrderBy(r => r.Audience).ThenBy(r => r.Key)
            .Select(r => new PointRuleDto(r.Id, r.Key, r.Audience, r.Label, r.Points, r.DailyCap, r.IsEnabled)).ToListAsync(ct);

    public async Task<PointRuleDto> UpdateRuleAsync(Guid id, UpdatePointRuleRequest request, CancellationToken ct)
    {
        var rule = await Db.PointRules.GetOrThrowAsync(id, ct);
        (rule.Label, rule.Points, rule.DailyCap, rule.IsEnabled) = (request.Label.Trim(), request.Points, request.DailyCap, request.IsEnabled);
        await Db.SaveChangesAsync(ct);
        return new PointRuleDto(rule.Id, rule.Key, rule.Audience, rule.Label, rule.Points, rule.DailyCap, rule.IsEnabled);
    }

    public async Task<RewardDto> CreateRewardAsync(SaveRewardRequest request, CancellationToken ct)
    {
        var reward = new Reward();
        Apply(reward, request);
        Db.Rewards.Add(reward);
        await Db.SaveChangesAsync(ct);
        return ToDto(reward);
    }

    public async Task<RewardDto> UpdateRewardAsync(Guid id, SaveRewardRequest request, CancellationToken ct)
    {
        var reward = await Db.Rewards.GetOrThrowAsync(id, ct);
        Apply(reward, request);
        await Db.SaveChangesAsync(ct);
        return ToDto(reward);
    }

    public Task DeleteRewardAsync(Guid id, string? reason, CancellationToken ct) => SoftDeleteAsync<Reward>(id, reason, null, ct);

    private async Task<Audience> AudienceOfAsync(Guid userId, CancellationToken ct) =>
        await Db.UserRoles.AnyAsync(r => r.UserId == userId && r.Role.Name == RoleNames.Vendor, ct) ? Audience.Vendor : Audience.Customer;

    private static void Apply(Reward r, SaveRewardRequest q) =>
        (r.Audience, r.Title, r.Description, r.Cost, r.Kind, r.Value, r.Stock, r.IsEnabled) = (q.Audience, q.Title.Trim(), q.Description, q.Cost, q.Kind, q.Value, q.Stock, q.IsEnabled);

    private static RewardDto ToDto(Reward r) => new(r.Id, r.Audience, r.Title, r.Description, r.Cost, r.Kind, r.Value, r.Stock, r.IsEnabled);
}
