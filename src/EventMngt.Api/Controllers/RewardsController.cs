using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Gamification;
using EventMngt.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMngt.Api.Controllers;

/// <summary>Points, levels, badges and rewards. Points come only from genuine actions, each counted once.</summary>
[Route("api/v{version:apiVersion}/rewards")]
[Authorize]
public sealed class RewardsController(IGamificationService gamification) : ApiControllerBase
{
    [HttpGet("level")]
    public async Task<ActionResult<ApiResponse<LevelInfoDto>>> Level(CancellationToken ct) => Success(await gamification.MyLevelAsync(ct));

    [HttpGet("history")]
    public async Task<ActionResult<ApiResponse<PagedResult<PointsEntryDto>>>> History([FromQuery] PageQuery query, CancellationToken ct) => Success(await gamification.MyHistoryAsync(query, ct));

    [HttpGet("badges")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BadgeDto>>>> Badges(CancellationToken ct) => Success(await gamification.MyBadgesAsync(ct));

    /// <summary>Rewards the caller can spend points on.</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RewardDto>>>> List(CancellationToken ct) => Success(await gamification.RewardsAsync(ct));

    [HttpPost("{id:guid}/redeem")]
    public async Task<ActionResult<ApiResponse<RedemptionDto>>> Redeem(Guid id, CancellationToken ct) => Success(await gamification.RedeemAsync(id, ct), "Redeemed.");

    [HttpGet("redemptions")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RedemptionDto>>>> Redemptions(CancellationToken ct) => Success(await gamification.MyRedemptionsAsync(ct));

    [HttpGet("rules"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PointRuleDto>>>> Rules(CancellationToken ct) => Success(await gamification.RulesAsync(ct));

    [HttpPut("rules/{id:guid}"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<PointRuleDto>>> UpdateRule(Guid id, UpdatePointRuleRequest request, CancellationToken ct) => Success(await gamification.UpdateRuleAsync(id, request, ct));

    [HttpPost, Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<RewardDto>>> Create(SaveRewardRequest request, CancellationToken ct) => CreatedData(await gamification.CreateRewardAsync(request, ct));

    [HttpPut("{id:guid}"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<RewardDto>>> Update(Guid id, SaveRewardRequest request, CancellationToken ct) => Success(await gamification.UpdateRewardAsync(id, request, ct));

    [HttpPost("{id:guid}/delete"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, DeleteRequest? request, CancellationToken ct)
    {
        await gamification.DeleteRewardAsync(id, request?.Reason, ct);
        return Done(Deleted);
    }
}
