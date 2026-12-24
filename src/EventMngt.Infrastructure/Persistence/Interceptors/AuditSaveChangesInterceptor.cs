using System.Text.Json;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Logging;
using EventMngt.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using EventMngt.Domain.Entities.Identity;
using EventMngt.Infrastructure.Identity;

namespace EventMngt.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Runs on every SaveChanges:
/// 1. fills Created/Updated audit columns,
/// 2. turns any physical delete into a soft delete (IsActiveStatus = false) — rows are never removed,
/// 3. writes an AuditLog row per changed entity in the same transaction (secrets are never written).
/// </summary>
public sealed class AuditSaveChangesInterceptor(ICurrentUser currentUser, TimeProvider clock, IMemoryCache cache) : SaveChangesInterceptor
{
    private readonly HashSet<Guid> _sessionChanges = [];

    private static readonly HashSet<string> Secret = ["PasswordHash", "TokenHash", "ReplacedByTokenHash", "SecurityStamp"];
    private static readonly HashSet<string> Skip = ["RowVersion", "CreatedAtUtc", "CreatedBy", "UpdatedAtUtc", "UpdatedBy"];
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is not null) Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null) Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        EvictSessions();
        return base.SavedChanges(eventData, result);
    }

    public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        EvictSessions();
        return base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    private void EvictSessions()
    {
        foreach (var id in _sessionChanges) UserSessionCache.Evict(cache, id);
        _sessionChanges.Clear();
    }

    private void Apply(DbContext context)
    {
        foreach (var u in context.ChangeTracker.Entries<User>().Where(e => e.State == EntityState.Modified &&
                     (e.Property(x => x.SecurityStamp).IsModified || e.Property(x => x.Status).IsModified || e.Property(x => x.IsActiveStatus).IsModified)))
        {
            _sessionChanges.Add(u.Entity.Id);
            UserSessionCache.Evict(cache, u.Entity.Id);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var userId = currentUser.UserId;
        var audits = new List<AuditLog>();

        foreach (var entry in context.ChangeTracker.Entries<BaseEntity>().ToList())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAtUtc = now;
                    entry.Entity.CreatedBy ??= userId;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAtUtc = now;
                    entry.Entity.UpdatedBy = userId;
                    break;
                case EntityState.Deleted:
                    // Safety net: a hard delete becomes a deactivation.
                    entry.State = EntityState.Modified;
                    entry.Entity.Deactivate(userId, "Deleted", now);
                    entry.Entity.UpdatedAtUtc = now;
                    entry.Entity.UpdatedBy = userId;
                    break;
                default:
                    continue;
            }
            var audit = BuildAudit(entry, now, userId);
            if (audit is not null) audits.Add(audit);
        }

        if (audits.Count > 0) context.Set<AuditLog>().AddRange(audits);
    }

    private AuditLog? BuildAudit(EntityEntry<BaseEntity> entry, DateTime now, Guid? userId)
    {
        var oldValues = new Dictionary<string, object?>();
        var newValues = new Dictionary<string, object?>();
        var changed = new List<string>();
        var added = entry.State == EntityState.Added;

        foreach (var p in entry.Properties)
        {
            var name = p.Metadata.Name;
            if (Skip.Contains(name)) continue;
            var secret = Secret.Contains(name);
            if (added)
            {
                newValues[name] = secret ? "***" : p.CurrentValue;
            }
            else if (p.IsModified && !Equals(p.OriginalValue, p.CurrentValue))
            {
                changed.Add(name);
                oldValues[name] = secret ? "***" : p.OriginalValue;
                newValues[name] = secret ? "***" : p.CurrentValue;
            }
        }
        if (!added && changed.Count == 0) return null;

        var action = added ? AuditAction.Create
            : changed.Contains(nameof(BaseEntity.IsActiveStatus)) ? (entry.Entity.IsActiveStatus ? AuditAction.Restore : AuditAction.Delete)
            : AuditAction.Update;

        return new AuditLog
        {
            UserId = userId,
            UserEmail = currentUser.Email,
            Action = action,
            EntityName = entry.Metadata.ClrType.Name,
            EntityId = entry.Entity.Id.ToString(),
            OldValues = oldValues.Count == 0 ? null : JsonSerializer.Serialize(oldValues, Json),
            NewValues = newValues.Count == 0 ? null : JsonSerializer.Serialize(newValues, Json),
            ChangedColumns = changed.Count == 0 ? null : string.Join(',', changed),
            IpAddress = currentUser.IpAddress,
            CorrelationId = currentUser.CorrelationId,
            CreatedAtUtc = now,
        };
    }
}
