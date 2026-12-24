using EventMngt.Domain.Common;

namespace EventMngt.Domain.Entities.Catalog;

/// <summary>Kind of vendor service: Photography, Catering, Venue selection…</summary>
public class ServiceType : BaseEntity
{
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? ShortDescription { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public string? Icon { get; set; }
    public List<string> Features { get; set; } = [];
    public List<string> Specialities { get; set; } = [];
    public decimal StartingPrice { get; set; }
    public int SortOrder { get; set; }
}
