using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Billing;
using EventMngt.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMngt.Api.Controllers;

/// <summary>Vendor invoices (membership and ads). Records only: payments are marked by an admin, never processed here.</summary>
[Route("api/v{version:apiVersion}/invoices")]
[Authorize]
public sealed class InvoicesController(IInvoiceService invoices) : ApiControllerBase
{
    [HttpGet, Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<PagedResult<InvoiceDto>>>> List([FromQuery] InvoiceQuery query, CancellationToken ct) => Success(await invoices.ListAsync(query, ct));

    [HttpGet("mine"), Authorize(Roles = RoleNames.Vendor)]
    public async Task<ActionResult<ApiResponse<PagedResult<InvoiceDto>>>> Mine([FromQuery] InvoiceQuery query, CancellationToken ct) => Success(await invoices.MineAsync(query, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<InvoiceDto>>> Get(Guid id, CancellationToken ct) => Success(await invoices.GetAsync(id, ct));

    [HttpPost, Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<InvoiceDto>>> Create(CreateInvoiceRequest request, CancellationToken ct) => CreatedData(await invoices.CreateAsync(request, ct));

    [HttpPost("{id:guid}/mark-paid"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<InvoiceDto>>> MarkPaid(Guid id, MarkPaidRequest request, CancellationToken ct) => Success(await invoices.MarkPaidAsync(id, request, ct));

    /// <summary>Invoices are never deleted: they are voided with a reason.</summary>
    [HttpPost("{id:guid}/void"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<InvoiceDto>>> Void(Guid id, VoidInvoiceRequest request, CancellationToken ct) => Success(await invoices.VoidAsync(id, request, ct));
}
