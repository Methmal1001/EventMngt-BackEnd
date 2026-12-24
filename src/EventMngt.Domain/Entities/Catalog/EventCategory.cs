using EventMngt.Domain.Common;

namespace EventMngt.Domain.Entities.Catalog;

/// <summary>What is being celebrated: Weddings, Birthdays, Corporate events…</summary>
public class EventCategory : BaseEntity
{
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public int SortOrder { get; set; }
}
