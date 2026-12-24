using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Catalog;
using EventMngt.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMngt.Api.Controllers;

/// <summary>Event categories (wedding, birthday…). Public reads, admin writes.</summary>
[Route("api/v{version:apiVersion}/categories")]
public sealed class CategoriesController(ICatalogService catalog) : ApiControllerBase
{
    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CategoryDto>>>> List([FromQuery] bool includeInactive, CancellationToken ct) =>
        Success(await catalog.CategoriesAsync(includeInactive && User.IsInRole(RoleNames.Admin), ct));

    [HttpGet("{idOrSlug}"), AllowAnonymous]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> Get(string idOrSlug, CancellationToken ct) => Success(await catalog.CategoryAsync(idOrSlug, ct));

    [HttpPost, Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> Create(SaveCategoryRequest request, CancellationToken ct) => CreatedData(await catalog.CreateCategoryAsync(request, ct));

    [HttpPut("{id:guid}"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> Update(Guid id, SaveCategoryRequest request, CancellationToken ct) => Success(await catalog.UpdateCategoryAsync(id, request, ct));

    [HttpPost("{id:guid}/delete"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, DeleteRequest? request, CancellationToken ct)
    {
        await catalog.DeleteCategoryAsync(id, request?.Reason, ct);
        return Done(Deleted);
    }

    [HttpPost("{id:guid}/restore"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<object>>> Restore(Guid id, CancellationToken ct)
    {
        await catalog.RestoreCategoryAsync(id, ct);
        return Done(Restored);
    }
}

/// <summary>Service types (photography, catering…). Public reads, admin writes.</summary>
[Route("api/v{version:apiVersion}/service-types")]
public sealed class ServiceTypesController(ICatalogService catalog) : ApiControllerBase
{
    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ServiceTypeDto>>>> List([FromQuery] bool includeInactive, CancellationToken ct) =>
        Success(await catalog.ServiceTypesAsync(includeInactive && User.IsInRole(RoleNames.Admin), ct));

    [HttpGet("{idOrSlug}"), AllowAnonymous]
    public async Task<ActionResult<ApiResponse<ServiceTypeDto>>> Get(string idOrSlug, CancellationToken ct) => Success(await catalog.ServiceTypeAsync(idOrSlug, ct));

    [HttpPost, Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<ServiceTypeDto>>> Create(SaveServiceTypeRequest request, CancellationToken ct) => CreatedData(await catalog.CreateServiceTypeAsync(request, ct));

    [HttpPut("{id:guid}"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<ServiceTypeDto>>> Update(Guid id, SaveServiceTypeRequest request, CancellationToken ct) => Success(await catalog.UpdateServiceTypeAsync(id, request, ct));

    [HttpPost("{id:guid}/delete"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, DeleteRequest? request, CancellationToken ct)
    {
        await catalog.DeleteServiceTypeAsync(id, request?.Reason, ct);
        return Done(Deleted);
    }

    [HttpPost("{id:guid}/restore"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<object>>> Restore(Guid id, CancellationToken ct)
    {
        await catalog.RestoreServiceTypeAsync(id, ct);
        return Done(Restored);
    }
}
