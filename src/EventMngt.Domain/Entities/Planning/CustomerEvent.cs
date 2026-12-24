using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Catalog;
using EventMngt.Domain.Entities.Identity;
using EventMngt.Domain.Entities.Vendors;
using EventMngt.Domain.Enums;

namespace EventMngt.Domain.Entities.Planning;

/// <summary>A customer's own event plan: checklist, guest list, budget and shortlisted vendors.</summary>
public class CustomerEvent : BaseEntity
{
    public Guid CustomerId { get; set; }
    public User Customer { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public EventCategory Category { get; set; } = null!;
    public DateOnly EventDate { get; set; }
    public string? Location { get; set; }
    public decimal Budget { get; set; }
    public string? Description { get; set; }
    public int GuestCount { get; set; }
    public string? Notes { get; set; }
    public ICollection<EventTask> Tasks { get; set; } = [];
    public ICollection<EventGuest> Guests { get; set; } = [];
    public ICollection<EventBudgetItem> BudgetItems { get; set; } = [];
    public ICollection<EventShortlistedVendor> ShortlistedVendors { get; set; } = [];
}

public class EventTask : BaseEntity
{
    public Guid CustomerEventId { get; set; }
    public CustomerEvent CustomerEvent { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public bool IsDone { get; set; }
    public DateOnly? DueDate { get; set; }
    public Guid? ServiceTypeId { get; set; }
    public int SortOrder { get; set; }
}

public class EventGuest : BaseEntity
{
    public Guid CustomerEventId { get; set; }
    public CustomerEvent CustomerEvent { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? GroupName { get; set; }
    public RsvpStatus Rsvp { get; set; } = RsvpStatus.Pending;
}

public class EventBudgetItem : BaseEntity
{
    public Guid CustomerEventId { get; set; }
    public CustomerEvent CustomerEvent { get; set; } = null!;
    public string Label { get; set; } = string.Empty;
    public decimal Estimated { get; set; }
    public decimal Actual { get; set; }
}

public class EventShortlistedVendor : BaseEntity
{
    public Guid CustomerEventId { get; set; }
    public CustomerEvent CustomerEvent { get; set; } = null!;
    public Guid VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
}
