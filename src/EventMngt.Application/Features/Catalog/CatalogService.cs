using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Extensions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Common;
using EventMngt.Domain.Entities.Catalog;
using Microsoft.EntityFrameworkCore;

namespace EventMngt.Application.Features.Catalog;

public interface ICatalogService
{
    Task<IReadOnlyList<CategoryDto>> CategoriesAsync(bool includeInactive, CancellationToken ct);
    Task<CategoryDto> CategoryAsync(string idOrSlug, CancellationToken ct);
    Task<CategoryDto> CreateCategoryAsync(SaveCategoryRequest request, CancellationToken ct);
    Task<CategoryDto> UpdateCategoryAsync(Guid id, SaveCategoryRequest request, CancellationToken ct);
    Task DeleteCategoryAsync(Guid id, string? reason, CancellationToken ct);
    Task RestoreCategoryAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<ServiceTypeDto>> ServiceTypesAsync(bool includeInactive, CancellationToken ct);
    Task<ServiceTypeDto> ServiceTypeAsync(string idOrSlug, CancellationToken ct);
    Task<ServiceTypeDto> CreateServiceTypeAsync(SaveServiceTypeRequest request, CancellationToken ct);
    Task<ServiceTypeDto> UpdateServiceTypeAsync(Guid id, SaveServiceTypeRequest request, CancellationToken ct);
    Task DeleteServiceTypeAsync(Guid id, string? reason, CancellationToken ct);
    Task RestoreServiceTypeAsync(Guid id, CancellationToken ct);
}

public sealed class CatalogService(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock)
    : ServiceBase(db, currentUser, clock), ICatalogService
{
    // ---------- Event categories ----------

    public async Task<IReadOnlyList<CategoryDto>> CategoriesAsync(bool includeInactive, CancellationToken ct) =>
        await CategoryQuery(Db.EventCategories.AsNoTracking().WithInactive(includeInactive && CurrentUser.IsAdmin).OrderBy(c => c.SortOrder).ThenBy(c => c.Name)).ToListAsync(ct);

    public async Task<CategoryDto> CategoryAsync(string idOrSlug, CancellationToken ct)
    {
        var isId = Guid.TryParse(idOrSlug, out var id);
        return await CategoryQuery(Db.EventCategories.AsNoTracking().Where(c => isId ? c.Id == id : c.Slug == idOrSlug)).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Category", idOrSlug);
    }

    public async Task<CategoryDto> CreateCategoryAsync(SaveCategoryRequest request, CancellationToken ct)
    {
        var entity = new EventCategory();
        await ApplyAsync(entity, request, ct);
        Db.EventCategories.Add(entity);
        await Db.SaveChangesAsync(ct);
        return await CategoryAsync(entity.Id.ToString(), ct);
    }

    public async Task<CategoryDto> UpdateCategoryAsync(Guid id, SaveCategoryRequest request, CancellationToken ct)
    {
        var entity = await Db.EventCategories.GetOrThrowAsync(id, ct);
        await ApplyAsync(entity, request, ct);
        await Db.SaveChangesAsync(ct);
        return await CategoryAsync(id.ToString(), ct);
    }

    public Task DeleteCategoryAsync(Guid id, string? reason, CancellationToken ct) => SoftDeleteAsync<EventCategory>(id, reason, null, ct);
    public Task RestoreCategoryAsync(Guid id, CancellationToken ct) => RestoreAsync<EventCategory>(id, ct);

    private IQueryable<CategoryDto> CategoryQuery(IQueryable<EventCategory> source) =>
        source
            .Select(c => new CategoryDto(c.Id, c.Slug, c.Name, c.Description, c.ImageUrl, c.SortOrder,
                Db.VendorCategories.Count(v => v.CategoryId == c.Id && v.Vendor.Status == Domain.Enums.AccountStatus.Active), c.IsActiveStatus));

    private async Task ApplyAsync(EventCategory e, SaveCategoryRequest r, CancellationToken ct)
    {
        var slug = string.IsNullOrWhiteSpace(r.Slug) ? Slug.From(r.Name) : r.Slug;
        if (await Db.EventCategories.IgnoreQueryFilters().AnyAsync(c => c.Slug == slug && c.Id != e.Id, ct))
            throw RequestValidationException.For(nameof(r.Slug), $"The slug '{slug}' is already used.");
        (e.Name, e.Slug, e.Description, e.ImageUrl, e.SortOrder) = (r.Name.Trim(), slug, r.Description, r.ImageUrl, r.SortOrder);
    }

    // ---------- Service types ----------

    public async Task<IReadOnlyList<ServiceTypeDto>> ServiceTypesAsync(bool includeInactive, CancellationToken ct) =>
        await ServiceQuery(Db.ServiceTypes.AsNoTracking().WithInactive(includeInactive && CurrentUser.IsAdmin).OrderBy(s => s.SortOrder).ThenBy(s => s.Name)).ToListAsync(ct);

    public async Task<ServiceTypeDto> ServiceTypeAsync(string idOrSlug, CancellationToken ct)
    {
        var isId = Guid.TryParse(idOrSlug, out var id);
        return await ServiceQuery(Db.ServiceTypes.AsNoTracking().Where(s => isId ? s.Id == id : s.Slug == idOrSlug)).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Service type", idOrSlug);
    }

    public async Task<ServiceTypeDto> CreateServiceTypeAsync(SaveServiceTypeRequest request, CancellationToken ct)
    {
        var entity = new ServiceType();
        await ApplyAsync(entity, request, ct);
        Db.ServiceTypes.Add(entity);
        await Db.SaveChangesAsync(ct);
        return await ServiceTypeAsync(entity.Id.ToString(), ct);
    }

    public async Task<ServiceTypeDto> UpdateServiceTypeAsync(Guid id, SaveServiceTypeRequest request, CancellationToken ct)
    {
        var entity = await Db.ServiceTypes.GetOrThrowAsync(id, ct);
        await ApplyAsync(entity, request, ct);
        await Db.SaveChangesAsync(ct);
        return await ServiceTypeAsync(id.ToString(), ct);
    }

    public Task DeleteServiceTypeAsync(Guid id, string? reason, CancellationToken ct) => SoftDeleteAsync<ServiceType>(id, reason, null, ct);
    public Task RestoreServiceTypeAsync(Guid id, CancellationToken ct) => RestoreAsync<ServiceType>(id, ct);

    private IQueryable<ServiceTypeDto> ServiceQuery(IQueryable<ServiceType> source) =>
        source
            .Select(s => new ServiceTypeDto(s.Id, s.Slug, s.Name, s.ShortDescription, s.Description, s.ImageUrl, s.Icon, s.Features, s.Specialities, s.StartingPrice, s.SortOrder,
                Db.Vendors.Count(v => v.ServiceTypeId == s.Id && v.Status == Domain.Enums.AccountStatus.Active), s.IsActiveStatus));

    private async Task ApplyAsync(ServiceType e, SaveServiceTypeRequest r, CancellationToken ct)
    {
        var slug = string.IsNullOrWhiteSpace(r.Slug) ? Slug.From(r.Name) : r.Slug;
        if (await Db.ServiceTypes.IgnoreQueryFilters().AnyAsync(s => s.Slug == slug && s.Id != e.Id, ct))
            throw RequestValidationException.For(nameof(r.Slug), $"The slug '{slug}' is already used.");
        (e.Name, e.Slug, e.ShortDescription, e.Description, e.ImageUrl, e.Icon, e.StartingPrice, e.SortOrder) =
            (r.Name.Trim(), slug, r.ShortDescription, r.Description, r.ImageUrl, r.Icon, r.StartingPrice, r.SortOrder);
        e.Features = r.Features ?? [];
        e.Specialities = r.Specialities ?? [];
    }
}
