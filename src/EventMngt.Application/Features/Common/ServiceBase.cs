using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace EventMngt.Application.Features.Common;

/// <summary>Shared helpers for feature services, including the standard "delete = deactivate" behaviour.</summary>
public abstract class ServiceBase(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock)
{
    protected IAppDbContext Db { get; } = db;
    protected ICurrentUser CurrentUser { get; } = currentUser;
    protected TimeProvider Clock { get; } = clock;
    protected DateTime UtcNow => Clock.GetUtcNow().UtcDateTime;
    protected DateOnly Today => DateOnly.FromDateTime(UtcNow);

    /// <summary>Sets IsActiveStatus = false. <paramref name="authorize"/> runs before the change (throw ForbiddenException to block it).</summary>
    protected async Task SoftDeleteAsync<T>(Guid id, string? reason, Func<T, Task>? authorize, CancellationToken ct) where T : BaseEntity
    {
        var entity = await Db.Set<T>().FirstOrDefaultAsync(e => e.Id == id, ct) ?? throw new NotFoundException(typeof(T).Name, id);
        if (authorize is not null) await authorize(entity);
        entity.Deactivate(CurrentUser.UserId, reason, UtcNow);
        await Db.SaveChangesAsync(ct);
    }

    /// <summary>Admins only: brings a deleted row back.</summary>
    protected async Task RestoreAsync<T>(Guid id, CancellationToken ct) where T : BaseEntity
    {
        if (!CurrentUser.IsAdmin) throw new ForbiddenException();
        var entity = await Db.Set<T>().IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == id, ct) ?? throw new NotFoundException(typeof(T).Name, id);
        entity.Restore();
        await Db.SaveChangesAsync(ct);
    }

    /// <summary>For SoftDeleteAsync authorisers: passes when allowed (or the caller is an admin), otherwise throws Forbidden.</summary>
    protected Task Require(bool allowed) => allowed || CurrentUser.IsAdmin ? Task.CompletedTask : throw new ForbiddenException();

    protected void EnsureAdminOr(bool allowed)
    {
        if (!allowed && !CurrentUser.IsAdmin) throw new ForbiddenException();
    }

    /// <summary>Vendor profile owned by the caller (vendors), or null.</summary>
    protected Task<Guid?> MyVendorIdAsync(CancellationToken ct)
    {
        var userId = CurrentUser.UserId;
        return Db.Vendors.Where(v => v.OwnerUserId == userId).Select(v => (Guid?)v.Id).FirstOrDefaultAsync(ct);
    }
}
