using System.Globalization;
using System.Text;
using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Models;
using EventMngt.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace EventMngt.Application.Common.Extensions;

public static class QueryExtensions
{
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> query, PageQuery page, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        var items = await query.Skip((page.Page - 1) * page.PageSize).Take(page.PageSize).ToListAsync(ct);
        return new PagedResult<T>(items, page.Page, page.PageSize, total);
    }

    /// <summary>Includes deleted rows only when an admin asks for them.</summary>
    public static IQueryable<T> WithInactive<T>(this IQueryable<T> query, bool include) where T : BaseEntity =>
        include ? query.IgnoreQueryFilters() : query;

    public static async Task<T> GetOrThrowAsync<T>(this IQueryable<T> query, Guid id, CancellationToken ct) where T : BaseEntity =>
        await query.FirstOrDefaultAsync(e => e.Id == id, ct) ?? throw new NotFoundException(typeof(T).Name, id);

    public static IQueryable<T> OrderByKey<T, TKey>(this IQueryable<T> query, System.Linq.Expressions.Expression<Func<T, TKey>> key, bool descending) =>
        descending ? query.OrderByDescending(key) : query.OrderBy(key);
}

public static class Slug
{
    /// <summary>"Bloom &amp; Bough Florals" → "bloom-bough-florals"</summary>
    public static string From(string text)
    {
        var normalized = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        var dash = false;
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) { sb.Append(c); dash = false; }
            else if (!dash && sb.Length > 0) { sb.Append('-'); dash = true; }
        }
        return sb.ToString().Trim('-');
    }
}
