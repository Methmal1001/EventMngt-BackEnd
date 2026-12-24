using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Extensions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Features.Common;
using EventMngt.Application.Features.Gamification;
using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Planning;
using Microsoft.EntityFrameworkCore;

namespace EventMngt.Application.Features.Planning;

public interface IPlanningService
{
    Task<IReadOnlyList<CustomerEventSummaryDto>> MineAsync(bool upcomingOnly, CancellationToken ct);
    Task<CustomerEventDto> GetAsync(Guid id, CancellationToken ct);
    Task<CustomerEventDto> CreateAsync(SaveCustomerEventRequest request, CancellationToken ct);
    Task<CustomerEventDto> UpdateAsync(Guid id, SaveCustomerEventRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, string? reason, CancellationToken ct);

    Task<EventTaskDto> AddTaskAsync(Guid eventId, SaveTaskRequest request, CancellationToken ct);
    Task<EventTaskDto> UpdateTaskAsync(Guid eventId, Guid taskId, SaveTaskRequest request, CancellationToken ct);
    Task<EventTaskDto> ToggleTaskAsync(Guid eventId, Guid taskId, CancellationToken ct);
    Task DeleteTaskAsync(Guid eventId, Guid taskId, string? reason, CancellationToken ct);

    Task<EventGuestDto> AddGuestAsync(Guid eventId, SaveGuestRequest request, CancellationToken ct);
    Task<EventGuestDto> UpdateGuestAsync(Guid eventId, Guid guestId, SaveGuestRequest request, CancellationToken ct);
    Task DeleteGuestAsync(Guid eventId, Guid guestId, string? reason, CancellationToken ct);

    Task<BudgetItemDto> AddBudgetItemAsync(Guid eventId, SaveBudgetItemRequest request, CancellationToken ct);
    Task<BudgetItemDto> UpdateBudgetItemAsync(Guid eventId, Guid itemId, SaveBudgetItemRequest request, CancellationToken ct);
    Task DeleteBudgetItemAsync(Guid eventId, Guid itemId, string? reason, CancellationToken ct);

    Task ShortlistVendorAsync(Guid eventId, Guid vendorId, CancellationToken ct);
    Task RemoveShortlistedVendorAsync(Guid eventId, Guid vendorId, CancellationToken ct);
}

public sealed class PlanningService(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock, IGamificationService gamification)
    : ServiceBase(db, currentUser, clock), IPlanningService
{
    /// <summary>Starter checklist for a new event, so the planner is useful straight away.</summary>
    private static readonly string[] StarterTasks = ["Set your budget", "Choose a venue", "Book a photographer", "Plan food and drinks", "Send invitations", "Confirm vendors one week before"];

    public async Task<IReadOnlyList<CustomerEventSummaryDto>> MineAsync(bool upcomingOnly, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var today = Today;
        return await Db.CustomerEvents.AsNoTracking().Where(e => e.CustomerId == me && (!upcomingOnly || e.EventDate >= today)).OrderBy(e => e.EventDate)
            .Select(e => new CustomerEventSummaryDto(e.Id, e.Name, e.CategoryId, e.Category.Name, e.EventDate, e.Location, e.Budget, e.GuestCount,
                e.Tasks.Count, e.Tasks.Count(t => t.IsDone), e.Tasks.Count == 0 ? 0 : 100 * e.Tasks.Count(t => t.IsDone) / e.Tasks.Count, e.ShortlistedVendors.Count))
            .ToListAsync(ct);
    }

    public async Task<CustomerEventDto> GetAsync(Guid id, CancellationToken ct)
    {
        var e = await Db.CustomerEvents.AsNoTracking().Include(x => x.Category).Include(x => x.Tasks).Include(x => x.Guests)
            .Include(x => x.BudgetItems).Include(x => x.ShortlistedVendors).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Event", id);
        if (e.CustomerId != CurrentUser.RequireUserId() && !CurrentUser.IsAdmin) throw new NotFoundException("Event", id);
        var done = e.Tasks.Count(t => t.IsDone);
        return new CustomerEventDto(e.Id, e.Name, e.CategoryId, e.Category.Name, e.EventDate, e.Location, e.Budget, e.Description, e.GuestCount, e.Notes,
            e.Tasks.Count == 0 ? 0 : 100 * done / e.Tasks.Count, e.BudgetItems.Sum(b => b.Actual),
            e.Tasks.OrderBy(t => t.IsDone).ThenBy(t => t.DueDate ?? DateOnly.MaxValue).ThenBy(t => t.SortOrder).Select(ToDto).ToList(),
            e.Guests.OrderBy(g => g.Name).Select(g => new EventGuestDto(g.Id, g.Name, g.Phone, g.GroupName, g.Rsvp)).ToList(),
            e.BudgetItems.OrderBy(b => b.Label).Select(b => new BudgetItemDto(b.Id, b.Label, b.Estimated, b.Actual)).ToList(),
            e.ShortlistedVendors.Select(v => v.VendorId).ToList());
    }

    public async Task<CustomerEventDto> CreateAsync(SaveCustomerEventRequest r, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var e = new CustomerEvent { CustomerId = me };
        await ApplyAsync(e, r, ct);
        for (var i = 0; i < StarterTasks.Length; i++) e.Tasks.Add(new EventTask { CustomerEventId = e.Id, Title = StarterTasks[i], SortOrder = i });
        Db.CustomerEvents.Add(e);
        await gamification.AwardAsync(me, "event_created", e.Id.ToString(), ct);
        await Db.SaveChangesAsync(ct);
        return await GetAsync(e.Id, ct);
    }

    public async Task<CustomerEventDto> UpdateAsync(Guid id, SaveCustomerEventRequest r, CancellationToken ct)
    {
        var e = await OwnedAsync(id, ct);
        await ApplyAsync(e, r, ct);
        await Db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public Task DeleteAsync(Guid id, string? reason, CancellationToken ct)
    {
        var me = CurrentUser.UserId;
        return SoftDeleteAsync<CustomerEvent>(id, reason, e => Require(e.CustomerId == me), ct);
    }

    // ---------- tasks ----------

    public async Task<EventTaskDto> AddTaskAsync(Guid eventId, SaveTaskRequest r, CancellationToken ct)
    {
        await OwnedAsync(eventId, ct);
        var order = await Db.EventTasks.Where(t => t.CustomerEventId == eventId).MaxAsync(t => (int?)t.SortOrder, ct) ?? -1;
        var task = new EventTask { CustomerEventId = eventId, Title = r.Title.Trim(), DueDate = r.DueDate, ServiceTypeId = r.ServiceTypeId, IsDone = r.IsDone, SortOrder = order + 1 };
        Db.EventTasks.Add(task);
        await Db.SaveChangesAsync(ct);
        return ToDto(task);
    }

    public async Task<EventTaskDto> UpdateTaskAsync(Guid eventId, Guid taskId, SaveTaskRequest r, CancellationToken ct)
    {
        var task = await ChildAsync(Db.EventTasks, eventId, taskId, t => t.CustomerEventId, ct);
        (task.Title, task.DueDate, task.ServiceTypeId, task.IsDone) = (r.Title.Trim(), r.DueDate, r.ServiceTypeId, r.IsDone);
        await Db.SaveChangesAsync(ct);
        return ToDto(task);
    }

    public async Task<EventTaskDto> ToggleTaskAsync(Guid eventId, Guid taskId, CancellationToken ct)
    {
        var task = await ChildAsync(Db.EventTasks, eventId, taskId, t => t.CustomerEventId, ct);
        task.IsDone = !task.IsDone;
        // One award per task ever, so ticking and unticking earns nothing extra.
        if (task.IsDone) await gamification.AwardAsync(CurrentUser.RequireUserId(), "task_completed", task.Id.ToString(), ct);
        await Db.SaveChangesAsync(ct);
        return ToDto(task);
    }

    public async Task DeleteTaskAsync(Guid eventId, Guid taskId, string? reason, CancellationToken ct)
    {
        await OwnedAsync(eventId, ct);
        await SoftDeleteAsync<EventTask>(taskId, reason, t => Require(t.CustomerEventId == eventId), ct);
    }

    // ---------- guests ----------

    public async Task<EventGuestDto> AddGuestAsync(Guid eventId, SaveGuestRequest r, CancellationToken ct)
    {
        await OwnedAsync(eventId, ct);
        var g = new EventGuest { CustomerEventId = eventId, Name = r.Name.Trim(), Phone = r.Phone?.Trim(), GroupName = r.GroupName?.Trim(), Rsvp = r.Rsvp };
        Db.EventGuests.Add(g);
        await Db.SaveChangesAsync(ct);
        return new EventGuestDto(g.Id, g.Name, g.Phone, g.GroupName, g.Rsvp);
    }

    public async Task<EventGuestDto> UpdateGuestAsync(Guid eventId, Guid guestId, SaveGuestRequest r, CancellationToken ct)
    {
        var g = await ChildAsync(Db.EventGuests, eventId, guestId, x => x.CustomerEventId, ct);
        (g.Name, g.Phone, g.GroupName, g.Rsvp) = (r.Name.Trim(), r.Phone?.Trim(), r.GroupName?.Trim(), r.Rsvp);
        await Db.SaveChangesAsync(ct);
        return new EventGuestDto(g.Id, g.Name, g.Phone, g.GroupName, g.Rsvp);
    }

    public async Task DeleteGuestAsync(Guid eventId, Guid guestId, string? reason, CancellationToken ct)
    {
        await OwnedAsync(eventId, ct);
        await SoftDeleteAsync<EventGuest>(guestId, reason, g => Require(g.CustomerEventId == eventId), ct);
    }

    // ---------- budget ----------

    public async Task<BudgetItemDto> AddBudgetItemAsync(Guid eventId, SaveBudgetItemRequest r, CancellationToken ct)
    {
        await OwnedAsync(eventId, ct);
        var b = new EventBudgetItem { CustomerEventId = eventId, Label = r.Label.Trim(), Estimated = r.Estimated, Actual = r.Actual };
        Db.EventBudgetItems.Add(b);
        await Db.SaveChangesAsync(ct);
        return new BudgetItemDto(b.Id, b.Label, b.Estimated, b.Actual);
    }

    public async Task<BudgetItemDto> UpdateBudgetItemAsync(Guid eventId, Guid itemId, SaveBudgetItemRequest r, CancellationToken ct)
    {
        var b = await ChildAsync(Db.EventBudgetItems, eventId, itemId, x => x.CustomerEventId, ct);
        (b.Label, b.Estimated, b.Actual) = (r.Label.Trim(), r.Estimated, r.Actual);
        await Db.SaveChangesAsync(ct);
        return new BudgetItemDto(b.Id, b.Label, b.Estimated, b.Actual);
    }

    public async Task DeleteBudgetItemAsync(Guid eventId, Guid itemId, string? reason, CancellationToken ct)
    {
        await OwnedAsync(eventId, ct);
        await SoftDeleteAsync<EventBudgetItem>(itemId, reason, b => Require(b.CustomerEventId == eventId), ct);
    }

    // ---------- shortlist ----------

    public async Task ShortlistVendorAsync(Guid eventId, Guid vendorId, CancellationToken ct)
    {
        await OwnedAsync(eventId, ct);
        if (!await Db.Vendors.AnyAsync(v => v.Id == vendorId, ct)) throw new NotFoundException("Vendor", vendorId);
        if (await Db.EventShortlistedVendors.AnyAsync(s => s.CustomerEventId == eventId && s.VendorId == vendorId, ct)) return;
        Db.EventShortlistedVendors.Add(new EventShortlistedVendor { CustomerEventId = eventId, VendorId = vendorId });
        await Db.SaveChangesAsync(ct);
    }

    public async Task RemoveShortlistedVendorAsync(Guid eventId, Guid vendorId, CancellationToken ct)
    {
        await OwnedAsync(eventId, ct);
        var row = await Db.EventShortlistedVendors.FirstOrDefaultAsync(s => s.CustomerEventId == eventId && s.VendorId == vendorId, ct);
        if (row is null) return;
        row.Deactivate(CurrentUser.UserId, "Removed from shortlist", UtcNow);
        await Db.SaveChangesAsync(ct);
    }

    // ---------- helpers ----------

    private async Task<CustomerEvent> OwnedAsync(Guid id, CancellationToken ct)
    {
        var e = await Db.CustomerEvents.GetOrThrowAsync(id, ct);
        if (e.CustomerId != CurrentUser.RequireUserId()) throw new NotFoundException("Event", id);
        return e;
    }

    private async Task<T> ChildAsync<T>(DbSet<T> set, Guid eventId, Guid id, Func<T, Guid> parent, CancellationToken ct) where T : BaseEntity
    {
        await OwnedAsync(eventId, ct);
        var item = await set.GetOrThrowAsync(id, ct);
        if (parent(item) != eventId) throw new NotFoundException(typeof(T).Name, id);
        return item;
    }

    private async Task ApplyAsync(CustomerEvent e, SaveCustomerEventRequest r, CancellationToken ct)
    {
        if (!await Db.EventCategories.AnyAsync(c => c.Id == r.CategoryId, ct)) throw RequestValidationException.For(nameof(r.CategoryId), "Choose a valid event type.");
        (e.Name, e.CategoryId, e.EventDate, e.Location, e.Budget, e.Description, e.GuestCount, e.Notes) =
            (r.Name.Trim(), r.CategoryId, r.EventDate, r.Location?.Trim(), r.Budget, r.Description?.Trim(), r.GuestCount, r.Notes);
    }

    private static EventTaskDto ToDto(EventTask t) => new(t.Id, t.Title, t.IsDone, t.DueDate, t.ServiceTypeId, t.SortOrder);
}
