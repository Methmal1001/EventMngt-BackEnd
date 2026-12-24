namespace EventMngt.Application.Common.Models;

/// <summary>Standard list query: ?page=1&amp;pageSize=20&amp;search=…&amp;sortBy=name&amp;sortDir=asc&amp;includeInactive=false</summary>
public class PageQuery
{
    private int _page = 1;
    private int _pageSize = 20;
    public const int MaxPageSize = 100;

    public int Page { get => _page; set => _page = value < 1 ? 1 : value; }
    public int PageSize { get => _pageSize; set => _pageSize = value < 1 ? 20 : Math.Min(value, MaxPageSize); }
    public string? Search { get; set; }
    public string? SortBy { get; set; }
    public string? SortDir { get; set; }
    /// <summary>Admins only: also return deleted (inactive) rows.</summary>
    public bool IncludeInactive { get; set; }

    public bool Descending => string.Equals(SortDir, "desc", StringComparison.OrdinalIgnoreCase);
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasNext => Page < TotalPages;
    public bool HasPrevious => Page > 1;
}

/// <summary>Body of every "delete" request (POST …/{id}/delete). The row is deactivated, never removed.</summary>
public sealed record DeleteRequest(string? Reason);
