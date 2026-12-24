using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Extensions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Common;
using EventMngt.Application.Features.Gamification;
using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Identity;
using EventMngt.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventMngt.Application.Features.Users;

public interface IUserService
{
    Task<ProfileDto> MyProfileAsync(CancellationToken ct);
    Task<ProfileDto> UpdateMyProfileAsync(UpdateProfileRequest request, CancellationToken ct);
    Task<ProfileDto> UpdateMyPreferencesAsync(UpdatePreferencesRequest request, CancellationToken ct);
    /// <summary>The user's own "delete account": deactivates the account (IsActiveStatus = false) and ends all sessions.</summary>
    Task CloseMyAccountAsync(CloseAccountRequest request, CancellationToken ct);

    Task<PagedResult<AdminUserDto>> ListAsync(UserQuery query, CancellationToken ct);
    Task<AdminUserDto> GetAsync(Guid id, CancellationToken ct);
    Task<AdminUserDto> SetStatusAsync(Guid id, SetUserStatusRequest request, CancellationToken ct);
    Task<AdminUserDto> SetRolesAsync(Guid id, SetUserRolesRequest request, CancellationToken ct);
    Task UnlockAsync(Guid id, CancellationToken ct);
    Task DeleteAsync(Guid id, string? reason, CancellationToken ct);
    Task RestoreUserAsync(Guid id, CancellationToken ct);
}

public sealed class UserService(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock, IPasswordService passwords, IGamificationService gamification)
    : ServiceBase(db, currentUser, clock), IUserService
{
    public async Task<ProfileDto> MyProfileAsync(CancellationToken ct) => await ProfileAsync(CurrentUser.RequireUserId(), ct);

    public async Task<ProfileDto> UpdateMyProfileAsync(UpdateProfileRequest r, CancellationToken ct)
    {
        var userId = CurrentUser.RequireUserId();
        var user = await Db.Users.Include(u => u.PreferredCategories).FirstAsync(u => u.Id == userId, ct);
        user.Name = r.Name.Trim();
        user.PhoneNumber = Blank(r.PhoneNumber);
        user.AvatarUrl = Blank(r.AvatarUrl);
        user.Location = Blank(r.Location);
        user.Bio = Blank(r.Bio);
        if (r.Interests is not null) user.Interests = r.Interests.Select(i => i.Trim()).Where(i => i.Length > 0).Distinct().ToList();

        if (r.PreferredCategoryIds is not null)
        {
            var wanted = r.PreferredCategoryIds.Distinct().ToHashSet();
            var valid = await Db.EventCategories.Where(c => wanted.Contains(c.Id)).Select(c => c.Id).ToListAsync(ct);
            if (valid.Count != wanted.Count) throw RequestValidationException.For(nameof(r.PreferredCategoryIds), "One or more categories do not exist.");
            foreach (var old in user.PreferredCategories.Where(p => !wanted.Contains(p.CategoryId)).ToList()) { old.Deactivate(userId, "Preference removed", UtcNow); }
            foreach (var id in wanted.Where(id => user.PreferredCategories.All(p => p.CategoryId != id)))
                user.PreferredCategories.Add(new UserPreferredCategory { UserId = user.Id, CategoryId = id });
        }

        await Db.SaveChangesAsync(ct);
        var profile = await ProfileAsync(userId, ct);
        if (profile.CompletenessPercent == 100 && await gamification.AwardAsync(userId, "profile_completed", "profile", ct) > 0)
            await Db.SaveChangesAsync(ct);
        return profile;
    }

    public async Task<ProfileDto> UpdateMyPreferencesAsync(UpdatePreferencesRequest r, CancellationToken ct)
    {
        var userId = CurrentUser.RequireUserId();
        var user = await Db.Users.FirstAsync(u => u.Id == userId, ct);
        var n = r.NotificationPreferences;
        var p = r.PrivacyPreferences;
        user.NotificationPreferences = new NotificationPreferences { Email = n.Email, Sms = n.Sms, Push = n.Push, Offers = n.Offers, Reminders = n.Reminders };
        user.PrivacyPreferences = new PrivacyPreferences { PublicProfile = p.PublicProfile, ShowReviewName = p.ShowReviewName, ShareActivity = p.ShareActivity };
        await Db.SaveChangesAsync(ct);
        return await ProfileAsync(userId, ct);
    }

    public async Task CloseMyAccountAsync(CloseAccountRequest r, CancellationToken ct)
    {
        var userId = CurrentUser.RequireUserId();
        var user = await Db.Users.FirstAsync(u => u.Id == userId, ct);
        if (passwords.Verify(user, r.Password) == PasswordCheck.Failed) throw RequestValidationException.For(nameof(r.Password), "Your password is incorrect.");
        if (CurrentUser.IsAdmin && await Db.UserRoles.CountAsync(x => x.Role.Name == RoleNames.Admin, ct) <= 1)
            throw new BusinessRuleException("You are the last admin. Add another admin before closing this account.");

        // Open requests can't be left hanging: cancel what is still pending.
        var open = await Db.Bookings.Include(b => b.StatusHistory)
            .Where(b => b.CustomerId == userId && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Quoted)).ToListAsync(ct);
        foreach (var b in open) b.Cancel(ActorType.Customer, userId, "Customer closed their account", UtcNow);

        user.Status = AccountStatus.Closed;
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.Deactivate(userId, "Closed by the account owner", UtcNow);
        foreach (var t in await Db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAtUtc == null).ToListAsync(ct))
        {
            t.RevokedAtUtc = UtcNow;
            t.RevokeReason = "Account closed";
        }
        await Db.SaveChangesAsync(ct);
    }

    public Task<PagedResult<AdminUserDto>> ListAsync(UserQuery q, CancellationToken ct)
    {
        var query = Db.Users.AsNoTracking().WithInactive(q.IncludeInactive);
        if (!string.IsNullOrWhiteSpace(q.Search)) query = query.Where(u => u.Name.Contains(q.Search) || u.Email.Contains(q.Search));
        if (!string.IsNullOrWhiteSpace(q.Role)) query = query.Where(u => u.UserRoles.Any(r => r.Role.Name == q.Role));
        if (q.Status is { } status) query = query.Where(u => u.Status == status);
        query = (q.SortBy?.ToLowerInvariant()) switch
        {
            "name" => query.OrderByKey(u => u.Name, q.Descending),
            "email" => query.OrderByKey(u => u.Email, q.Descending),
            "lastlogin" => query.OrderByKey(u => u.LastLoginAtUtc, q.Descending),
            _ => query.OrderByDescending(u => u.CreatedAtUtc),
        };
        return query.Select(ToAdminDto).ToPagedAsync(q, ct);
    }

    public async Task<AdminUserDto> GetAsync(Guid id, CancellationToken ct) =>
        await Db.Users.AsNoTracking().IgnoreQueryFilters().Where(u => u.Id == id).Select(ToAdminDto).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("User", id);

    public async Task<AdminUserDto> SetStatusAsync(Guid id, SetUserStatusRequest r, CancellationToken ct)
    {
        if (id == CurrentUser.UserId) throw new BusinessRuleException("You can't change the status of your own account.");
        var user = await Db.Users.GetOrThrowAsync(id, ct);
        user.Status = r.Status;
        if (r.Status != AccountStatus.Active)
        {
            user.SecurityStamp = Guid.NewGuid().ToString("N");
            foreach (var t in await Db.RefreshTokens.Where(t => t.UserId == id && t.RevokedAtUtc == null).ToListAsync(ct))
            {
                t.RevokedAtUtc = UtcNow;
                t.RevokeReason = $"Account {r.Status}: {r.Reason}";
            }
        }
        await Db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<AdminUserDto> SetRolesAsync(Guid id, SetUserRolesRequest r, CancellationToken ct)
    {
        var user = await Db.Users.Include(u => u.UserRoles).ThenInclude(x => x.Role).GetOrThrowAsync(id, ct);
        var wanted = r.Roles.Distinct().ToHashSet();
        if (id == CurrentUser.UserId && !wanted.Contains(RoleNames.Admin)) throw new BusinessRuleException("You can't remove your own admin role.");
        var roles = await Db.Roles.Where(x => wanted.Contains(x.Name)).ToListAsync(ct);
        foreach (var ur in user.UserRoles.Where(x => !wanted.Contains(x.Role.Name)).ToList()) { ur.Deactivate(CurrentUser.UserId, "Role removed", UtcNow); }
        foreach (var role in roles.Where(x => user.UserRoles.All(ur => ur.RoleId != x.Id))) user.UserRoles.Add(new UserRole { UserId = id, RoleId = role.Id });
        user.SecurityStamp = Guid.NewGuid().ToString("N"); // new roles take effect on next sign-in/refresh
        await Db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task UnlockAsync(Guid id, CancellationToken ct)
    {
        var user = await Db.Users.GetOrThrowAsync(id, ct);
        user.LockoutEndUtc = null;
        user.FailedLoginCount = 0;
        await Db.SaveChangesAsync(ct);
    }

    public Task DeleteAsync(Guid id, string? reason, CancellationToken ct)
    {
        if (id == CurrentUser.UserId) throw new BusinessRuleException("Use 'close my account' to remove your own account.");
        return SoftDeleteAsync<User>(id, reason, u =>
        {
            u.Status = AccountStatus.Closed;
            u.SecurityStamp = Guid.NewGuid().ToString("N");
            return Task.CompletedTask;
        }, ct);
    }

    public async Task RestoreUserAsync(Guid id, CancellationToken ct)
    {
        await RestoreAsync<User>(id, ct);
        var user = await Db.Users.FirstAsync(u => u.Id == id, ct);
        user.Status = AccountStatus.Active;
        await Db.SaveChangesAsync(ct);
    }

    private async Task<ProfileDto> ProfileAsync(Guid userId, CancellationToken ct)
    {
        var u = await Db.Users.AsNoTracking().Include(x => x.UserRoles).ThenInclude(x => x.Role).Include(x => x.PreferredCategories)
            .FirstOrDefaultAsync(x => x.Id == userId, ct) ?? throw new NotFoundException("User", userId);
        var checks = new (bool Ok, string Label)[]
        {
            (u.Name.Trim().Length > 0, "Full name"), (!string.IsNullOrWhiteSpace(u.PhoneNumber), "Phone number"), (!string.IsNullOrWhiteSpace(u.Location), "Location"),
            (!string.IsNullOrWhiteSpace(u.AvatarUrl), "Profile photo"), ((u.Bio ?? "").Trim().Length >= 10, "A short bio"), (u.Interests.Count > 0, "Interests"),
            (u.PreferredCategories.Count > 0, "Preferred event categories"),
        };
        var percent = (int)Math.Round(100.0 * checks.Count(c => c.Ok) / checks.Length);
        var n = u.NotificationPreferences;
        var p = u.PrivacyPreferences;
        return new ProfileDto(u.Id, u.Name, u.Email, u.PhoneNumber, u.AvatarUrl, u.Location, u.Bio, u.Interests,
            u.PreferredCategories.Select(c => c.CategoryId).ToList(), u.UserRoles.Select(r => r.Role.Name).ToList(), u.EmailConfirmed, u.ReferralCode,
            new NotificationPrefsDto(n.Email, n.Sms, n.Push, n.Offers, n.Reminders), new PrivacyPrefsDto(p.PublicProfile, p.ShowReviewName, p.ShareActivity),
            percent, checks.Where(c => !c.Ok).Select(c => c.Label).ToList(), u.CreatedAtUtc);
    }

    private static readonly System.Linq.Expressions.Expression<Func<User, AdminUserDto>> ToAdminDto = u =>
        new AdminUserDto(u.Id, u.Name, u.Email, u.PhoneNumber, u.UserRoles.Select(r => r.Role.Name).ToList(), u.Status, u.EmailConfirmed, u.LastLoginAtUtc, u.LockoutEndUtc, u.IsActiveStatus, u.CreatedAtUtc);

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
