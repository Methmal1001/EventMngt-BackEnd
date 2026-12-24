namespace EventMngt.Application.Features.Catalog;

public sealed record CategoryDto(Guid Id, string Slug, string Name, string? Description, string? ImageUrl, int SortOrder, int VendorCount, bool IsActiveStatus);
public sealed record SaveCategoryRequest(string Name, string? Slug, string? Description, string? ImageUrl, int SortOrder);

public sealed record ServiceTypeDto(Guid Id, string Slug, string Name, string? ShortDescription, string? Description, string? ImageUrl, string? Icon,
    IReadOnlyList<string> Features, IReadOnlyList<string> Specialities, decimal StartingPrice, int SortOrder, int VendorCount, bool IsActiveStatus);
public sealed record SaveServiceTypeRequest(string Name, string? Slug, string? ShortDescription, string? Description, string? ImageUrl, string? Icon,
    List<string>? Features, List<string>? Specialities, decimal StartingPrice, int SortOrder);
