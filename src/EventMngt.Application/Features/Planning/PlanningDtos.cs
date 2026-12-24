using EventMngt.Domain.Enums;

namespace EventMngt.Application.Features.Planning;

public sealed record EventTaskDto(Guid Id, string Title, bool IsDone, DateOnly? DueDate, Guid? ServiceTypeId, int SortOrder);
public sealed record EventGuestDto(Guid Id, string Name, string? Phone, string? GroupName, RsvpStatus Rsvp);
public sealed record BudgetItemDto(Guid Id, string Label, decimal Estimated, decimal Actual);

public sealed record CustomerEventSummaryDto(Guid Id, string Name, Guid CategoryId, string CategoryName, DateOnly EventDate, string? Location,
    decimal Budget, int GuestCount, int TaskCount, int TasksDone, int ProgressPercent, int VendorCount);

public sealed record CustomerEventDto(Guid Id, string Name, Guid CategoryId, string CategoryName, DateOnly EventDate, string? Location, decimal Budget,
    string? Description, int GuestCount, string? Notes, int ProgressPercent, decimal BudgetSpent, IReadOnlyList<EventTaskDto> Tasks,
    IReadOnlyList<EventGuestDto> Guests, IReadOnlyList<BudgetItemDto> BudgetItems, IReadOnlyList<Guid> ShortlistedVendorIds);

public sealed record SaveCustomerEventRequest(string Name, Guid CategoryId, DateOnly EventDate, string? Location, decimal Budget, string? Description, int GuestCount, string? Notes);
public sealed record SaveTaskRequest(string Title, DateOnly? DueDate, Guid? ServiceTypeId, bool IsDone);
public sealed record SaveGuestRequest(string Name, string? Phone, string? GroupName, RsvpStatus Rsvp);
public sealed record SaveBudgetItemRequest(string Label, decimal Estimated, decimal Actual);
