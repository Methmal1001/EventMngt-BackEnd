namespace EventMngt.Domain.Common;

/// <summary>Base for append-only log tables. They carry IsActiveStatus too, so logs can be archived without deleting them.</summary>
public abstract class LogEntity
{
    public long Id { get; set; }
    public bool IsActiveStatus { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
