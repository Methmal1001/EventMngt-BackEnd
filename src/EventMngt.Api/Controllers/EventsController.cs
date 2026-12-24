using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Planning;
using EventMngt.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMngt.Api.Controllers;

/// <summary>A customer's own events with their checklist, guests, budget and shortlisted vendors.</summary>
[Route("api/v{version:apiVersion}/events")]
[Authorize(Roles = RoleNames.Customer)]
public sealed class EventsController(IPlanningService planning) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CustomerEventSummaryDto>>>> Mine([FromQuery] bool upcomingOnly, CancellationToken ct) => Success(await planning.MineAsync(upcomingOnly, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<CustomerEventDto>>> Get(Guid id, CancellationToken ct) => Success(await planning.GetAsync(id, ct));

    /// <summary>Create an event; it starts with a suggested checklist.</summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<CustomerEventDto>>> Create(SaveCustomerEventRequest request, CancellationToken ct) => CreatedData(await planning.CreateAsync(request, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<CustomerEventDto>>> Update(Guid id, SaveCustomerEventRequest request, CancellationToken ct) => Success(await planning.UpdateAsync(id, request, ct));

    [HttpPost("{id:guid}/delete")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, DeleteRequest? request, CancellationToken ct)
    {
        await planning.DeleteAsync(id, request?.Reason, ct);
        return Done(Deleted);
    }

    [HttpPost("{id:guid}/tasks")]
    public async Task<ActionResult<ApiResponse<EventTaskDto>>> AddTask(Guid id, SaveTaskRequest request, CancellationToken ct) => CreatedData(await planning.AddTaskAsync(id, request, ct));

    [HttpPut("{id:guid}/tasks/{taskId:guid}")]
    public async Task<ActionResult<ApiResponse<EventTaskDto>>> UpdateTask(Guid id, Guid taskId, SaveTaskRequest request, CancellationToken ct) => Success(await planning.UpdateTaskAsync(id, taskId, request, ct));

    [HttpPost("{id:guid}/tasks/{taskId:guid}/toggle")]
    public async Task<ActionResult<ApiResponse<EventTaskDto>>> ToggleTask(Guid id, Guid taskId, CancellationToken ct) => Success(await planning.ToggleTaskAsync(id, taskId, ct));

    [HttpPost("{id:guid}/tasks/{taskId:guid}/delete")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteTask(Guid id, Guid taskId, DeleteRequest? request, CancellationToken ct)
    {
        await planning.DeleteTaskAsync(id, taskId, request?.Reason, ct);
        return Done(Deleted);
    }

    [HttpPost("{id:guid}/guests")]
    public async Task<ActionResult<ApiResponse<EventGuestDto>>> AddGuest(Guid id, SaveGuestRequest request, CancellationToken ct) => CreatedData(await planning.AddGuestAsync(id, request, ct));

    [HttpPut("{id:guid}/guests/{guestId:guid}")]
    public async Task<ActionResult<ApiResponse<EventGuestDto>>> UpdateGuest(Guid id, Guid guestId, SaveGuestRequest request, CancellationToken ct) => Success(await planning.UpdateGuestAsync(id, guestId, request, ct));

    [HttpPost("{id:guid}/guests/{guestId:guid}/delete")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteGuest(Guid id, Guid guestId, DeleteRequest? request, CancellationToken ct)
    {
        await planning.DeleteGuestAsync(id, guestId, request?.Reason, ct);
        return Done(Deleted);
    }

    [HttpPost("{id:guid}/budget")]
    public async Task<ActionResult<ApiResponse<BudgetItemDto>>> AddBudget(Guid id, SaveBudgetItemRequest request, CancellationToken ct) => CreatedData(await planning.AddBudgetItemAsync(id, request, ct));

    [HttpPut("{id:guid}/budget/{itemId:guid}")]
    public async Task<ActionResult<ApiResponse<BudgetItemDto>>> UpdateBudget(Guid id, Guid itemId, SaveBudgetItemRequest request, CancellationToken ct) => Success(await planning.UpdateBudgetItemAsync(id, itemId, request, ct));

    [HttpPost("{id:guid}/budget/{itemId:guid}/delete")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteBudget(Guid id, Guid itemId, DeleteRequest? request, CancellationToken ct)
    {
        await planning.DeleteBudgetItemAsync(id, itemId, request?.Reason, ct);
        return Done(Deleted);
    }

    [HttpPost("{id:guid}/vendors/{vendorId:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> Shortlist(Guid id, Guid vendorId, CancellationToken ct)
    {
        await planning.ShortlistVendorAsync(id, vendorId, ct);
        return Done("Added to the event.");
    }

    [HttpPost("{id:guid}/vendors/{vendorId:guid}/delete")]
    public async Task<ActionResult<ApiResponse<object>>> Unshortlist(Guid id, Guid vendorId, CancellationToken ct)
    {
        await planning.RemoveShortlistedVendorAsync(id, vendorId, ct);
        return Done("Removed from the event.");
    }
}
