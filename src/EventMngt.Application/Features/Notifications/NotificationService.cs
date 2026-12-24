using EventMngt.Application.Common.Extensions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Common;
using EventMngt.Domain.Entities.Messaging;
using EventMngt.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventMngt.Application.Features.Notifications;

public sealed record NotificationDto(Guid Id, NotificationType Type, string Title, string? Body, string? Link, bool IsRead, DateTime CreatedAtUtc);
public sealed record UnreadCountDto(int Count);

public interface INotificationService
{
    /// <summary>Queues a notification (saved with the caller's next SaveChanges).</summary>
    void Notify(Guid recipientUserId, NotificationType type, string title, string? body = null, string? link = null);
    Task<PagedResult<NotificationDto>> MineAsync(PageQuery query, bool unreadOnly, CancellationToken ct);
    Task<UnreadCountDto> UnreadCountAsync(CancellationToken ct);
    Task MarkReadAsync(Guid id, CancellationToken ct);
    Task MarkAllReadAsync(CancellationToken ct);
    Task DeleteAsync(Guid id, string? reason, CancellationToken ct);
}

public sealed class NotificationService(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock)
    : ServiceBase(db, currentUser, clock), INotificationService
{
    public void Notify(Guid recipientUserId, NotificationType type, string title, string? body = null, string? link = null) =>
        Db.Notifications.Add(new Notification { RecipientUserId = recipientUserId, Type = type, Title = title, Body = body, Link = link });

    public Task<PagedResult<NotificationDto>> MineAsync(PageQuery query, bool unreadOnly, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        return Db.Notifications.AsNoTracking().Where(n => n.RecipientUserId == me && (!unreadOnly || !n.IsRead))
            .OrderByDescending(n => n.CreatedAtUtc)
            .Select(n => new NotificationDto(n.Id, n.Type, n.Title, n.Body, n.Link, n.IsRead, n.CreatedAtUtc))
            .ToPagedAsync(query, ct);
    }

    public async Task<UnreadCountDto> UnreadCountAsync(CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        return new UnreadCountDto(await Db.Notifications.CountAsync(n => n.RecipientUserId == me && !n.IsRead, ct));
    }

    public async Task MarkReadAsync(Guid id, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var n = await Db.Notifications.Where(x => x.RecipientUserId == me).GetOrThrowAsync(id, ct);
        if (n.IsRead) return;
        n.IsRead = true;
        n.ReadAtUtc = UtcNow;
        await Db.SaveChangesAsync(ct);
    }

    public async Task MarkAllReadAsync(CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var unread = await Db.Notifications.Where(n => n.RecipientUserId == me && !n.IsRead).ToListAsync(ct);
        foreach (var n in unread) { n.IsRead = true; n.ReadAtUtc = UtcNow; }
        await Db.SaveChangesAsync(ct);
    }

    public Task DeleteAsync(Guid id, string? reason, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        return SoftDeleteAsync<Notification>(id, reason, n => Require(n.RecipientUserId == me), ct);
    }
}
