namespace EventMngt.Domain.Common;

/// <summary>
/// Base for every business table. Rows are never physically deleted: a "delete" request sets
/// <see cref="IsActiveStatus"/> to false and records who did it and why.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    /// <summary>False once the row has been deleted (deactivated) by a user. Inactive rows are hidden by default.</summary>
    public bool IsActiveStatus { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTime? DeactivatedAtUtc { get; set; }
    public Guid? DeactivatedBy { get; set; }
    public string? DeactivationReason { get; set; }

    /// <summary>Optimistic concurrency token (SQL Server rowversion).</summary>
    public byte[] RowVersion { get; set; } = [];

    public void Deactivate(Guid? by, string? reason, DateTime nowUtc)
    {
        if (!IsActiveStatus) return;
        IsActiveStatus = false;
        DeactivatedAtUtc = nowUtc;
        DeactivatedBy = by;
        DeactivationReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
    }

    public void Restore()
    {
        IsActiveStatus = true;
        DeactivatedAtUtc = null;
        DeactivatedBy = null;
        DeactivationReason = null;
    }
}
