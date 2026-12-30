using System.Security.Cryptography;
using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Extensions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Common;
using EventMngt.Application.Features.Gamification;
using EventMngt.Application.Features.Notifications;
using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Bookings;
using EventMngt.Domain.Entities.Identity;
using EventMngt.Domain.Entities.Messaging;
using EventMngt.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventMngt.Application.Features.Bookings;

public interface IBookingService
{
    Task<BookingDto> CreateAsync(CreateBookingRequest request, CancellationToken ct);
    Task<BookingDto> CreateForCustomerAsync(VendorBookingRequest request, CancellationToken ct);
    Task<PagedResult<BookingDto>> MineAsync(BookingQuery query, CancellationToken ct);
    Task<PagedResult<BookingDto>> AllAsync(BookingQuery query, CancellationToken ct);
    Task<BookingDto> GetAsync(Guid id, CancellationToken ct);
    Task<BookingDto> SendQuoteAsync(Guid id, SendQuoteRequest request, CancellationToken ct);
    Task<BookingDto> AcceptAsync(Guid id, CancellationToken ct);
    Task<BookingDto> DeclineAsync(Guid id, ReasonRequest request, CancellationToken ct);
    Task<BookingDto> StartAsync(Guid id, CancellationToken ct);
    Task<BookingDto> CompleteAsync(Guid id, CancellationToken ct);
    Task<BookingDto> CancelAsync(Guid id, ReasonRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, string? reason, CancellationToken ct);
}

public sealed class BookingService(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock, INotificationService notifications, IGamificationService gamification)
    : ServiceBase(db, currentUser, clock), IBookingService
{
    private static readonly BookingStatus[] QuoteStages = [BookingStatus.Pending, BookingStatus.Quoted, BookingStatus.Declined];

    public async Task<BookingDto> CreateAsync(CreateBookingRequest r, CancellationToken ct)
    {
        var customerId = CurrentUser.RequireUserId();
        var vendor = await Db.Vendors.FirstOrDefaultAsync(v => v.Id == r.VendorId && v.Status == AccountStatus.Active, ct) ?? throw new NotFoundException("Vendor", r.VendorId);
        if (vendor.OwnerUserId == customerId) throw new BusinessRuleException("You can't request a quote from your own business.");
        if (!await Db.EventCategories.AnyAsync(c => c.Id == r.CategoryId, ct)) throw RequestValidationException.For(nameof(r.CategoryId), "Choose a valid event type.");
        if (r.ListingId is { } lid && !await Db.Listings.AnyAsync(l => l.Id == lid && l.VendorId == vendor.Id && l.Status == ListingStatus.Published, ct))
            throw RequestValidationException.For(nameof(r.ListingId), "This listing is not available.");
        if (r.CustomerEventId is { } eid && !await Db.CustomerEvents.AnyAsync(e => e.Id == eid && e.CustomerId == customerId, ct))
            throw RequestValidationException.For(nameof(r.CustomerEventId), "Choose one of your events.");
        if (await Db.VendorUnavailableDates.AnyAsync(d => d.VendorId == vendor.Id && d.Date == r.EventDate, ct))
            throw new BusinessRuleException("This vendor is not available on that date. Try another date.");
        var duplicate = await Db.Bookings.AnyAsync(b => b.CustomerId == customerId && b.VendorId == vendor.Id && b.EventDate == r.EventDate
            && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Quoted), ct);
        if (duplicate) throw new ConflictException("You already have an open request with this vendor for that date.");

        var booking = new Booking
        {
            Reference = $"VLM-{UtcNow:yyMM}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(2))}",
            CustomerId = customerId, VendorId = vendor.Id, ListingId = r.ListingId, Tier = r.Tier, CustomerEventId = r.CustomerEventId,
            CategoryId = r.CategoryId, EventDate = r.EventDate, Location = r.Location.Trim(), Guests = r.Guests, Requirements = r.Requirements?.Trim(),
        };
        booking.StatusHistory.Add(new BookingStatusHistory { BookingId = booking.Id, Status = BookingStatus.Pending, Actor = ActorType.Customer, ActorUserId = customerId, Note = "Quote requested", CreatedAtUtc = UtcNow });
        Db.Bookings.Add(booking);
        notifications.Notify(vendor.OwnerUserId, NotificationType.Quote, "New quote request", $"{booking.Reference} · {r.EventDate:d MMM yyyy} · {r.Guests} guests", $"/vendor/quotes");
        await gamification.AwardAsync(customerId, "quote_requested", booking.Id.ToString(), ct);
        await Db.SaveChangesAsync(ct);
        return await GetAsync(booking.Id, ct);
    }

    public async Task<BookingDto> CreateForCustomerAsync(VendorBookingRequest r, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var vendor = await Db.Vendors.FirstOrDefaultAsync(v => v.OwnerUserId == me, ct) ?? throw new BusinessRuleException("Create your business profile first.");
        if (vendor.Status != AccountStatus.Active) throw new BusinessRuleException("Your business profile isn’t active yet, so you can’t book dates for customers.");
        if (r.CategoryId is { } cid && !await Db.EventCategories.AnyAsync(c => c.Id == cid, ct)) throw RequestValidationException.For(nameof(r.CategoryId), "Choose a valid event type.");
        if (r.ListingId is { } lid && !await Db.Listings.AnyAsync(l => l.Id == lid && l.VendorId == vendor.Id, ct))
            throw RequestValidationException.For(nameof(r.ListingId), "Choose one of your listings.");
        // Event type is optional: the listing's, else the vendor's, else the first one
        var categoryId = r.CategoryId
            ?? await Db.ListingCategories.Where(c => c.ListingId == r.ListingId).Select(c => (Guid?)c.CategoryId).FirstOrDefaultAsync(ct)
            ?? await Db.VendorCategories.Where(c => c.VendorId == vendor.Id).Select(c => (Guid?)c.CategoryId).FirstOrDefaultAsync(ct)
            ?? await Db.EventCategories.OrderBy(c => c.SortOrder).Select(c => c.Id).FirstAsync(ct);

        // Availability: not marked unavailable and not already booked (open proposals don't hold the date)
        if (await Db.VendorUnavailableDates.AnyAsync(d => d.VendorId == vendor.Id && d.Date == r.EventDate, ct))
            throw new BusinessRuleException("You marked this date as unavailable. Make it available in Settings first.");
        if (await IsBookedAsync(vendor.Id, r.EventDate, null, ct))
            throw new ConflictException("You already have a confirmed booking on this date.");

        var customer = await FindCustomerAsync(r.CustomerPhone, r.CustomerName, ct)
            ?? throw new BusinessRuleException($"No VELORA customer account has the number {r.CustomerPhone.Trim()}. Check the number on the customer’s profile, or ask them to add it.");
        if (customer.Id == me) throw new BusinessRuleException("You can't book your own business.");
        if (await Db.Bookings.AnyAsync(b => b.CustomerId == customer.Id && b.VendorId == vendor.Id && b.EventDate == r.EventDate
            && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Quoted), ct))
            throw new ConflictException("This customer already has an open request or booking with you for that date.");

        var today = Today;
        var booking = new Booking
        {
            Reference = $"VLM-{UtcNow:yyMM}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(2))}",
            CustomerId = customer.Id, VendorId = vendor.Id, ListingId = r.ListingId, Tier = r.Tier, CategoryId = categoryId,
            EventDate = r.EventDate, Location = r.Location?.Trim() ?? string.Empty, Guests = r.Guests ?? 0, Requirements = r.Message?.Trim(),
        };
        // The customer has until the event (at most two weeks) to confirm
        var confirmBy = r.EventDate < today.AddDays(14) ? r.EventDate : today.AddDays(14);
        booking.ProposeByVendor(r.Amount, r.Message?.Trim(), confirmBy, me, UtcNow);
        Db.Bookings.Add(booking);

        var price = r.Amount is { } amount ? $", LKR {amount:N0}" : "";
        var text = $"{vendor.Name} booked {r.EventDate:dddd d MMMM yyyy} for you ({booking.Reference}{price}). " +
                   $"Please confirm by {confirmBy:d MMM yyyy}. The date is reserved for you once you confirm.";
        notifications.Notify(customer.Id, NotificationType.Booking, "Please confirm your booking", text, $"/customer/bookings/{booking.Id}");
        // Same note in the customer's messages, in their one thread with this vendor
        var conversation = await Db.Conversations.FirstOrDefaultAsync(c => c.CustomerId == customer.Id && c.VendorId == vendor.Id, ct);
        if (conversation is null)
        {
            conversation = new Conversation { CustomerId = customer.Id, VendorId = vendor.Id, Subject = $"Booking {booking.Reference}", LastMessageAtUtc = UtcNow };
            Db.Conversations.Add(conversation);
        }
        conversation.Messages.Add(new Message { ConversationId = conversation.Id, SenderUserId = me, SenderType = ActorType.Vendor, CreatedAtUtc = UtcNow,
            Body = $"Hi {customer.Name}, {text} Open “My bookings” to confirm or decline." });
        conversation.LastMessageAtUtc = UtcNow;

        await Db.SaveChangesAsync(ct);
        return await GetAsync(booking.Id, ct);
    }

    public async Task<PagedResult<BookingDto>> MineAsync(BookingQuery q, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var vendorId = await MyVendorIdAsync(ct);
        var query = Db.Bookings.AsNoTracking().Where(b => b.CustomerId == me || (vendorId != null && b.VendorId == vendorId));
        return await Project(Filter(query, q)).ToPagedAsync(q, ct);
    }

    public Task<PagedResult<BookingDto>> AllAsync(BookingQuery q, CancellationToken ct)
    {
        var query = Db.Bookings.AsNoTracking().WithInactive(q.IncludeInactive);
        if (q.VendorId is { } vid) query = query.Where(b => b.VendorId == vid);
        return Project(Filter(query, q)).ToPagedAsync(q, ct);
    }

    public async Task<BookingDto> GetAsync(Guid id, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var vendorId = await MyVendorIdAsync(ct);
        return await Project(Db.Bookings.AsNoTracking().Where(b => b.Id == id && (CurrentUser.IsAdmin || b.CustomerId == me || b.VendorId == vendorId)))
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Booking", id);
    }

    public async Task<BookingDto> SendQuoteAsync(Guid id, SendQuoteRequest r, CancellationToken ct)
    {
        var b = await AsVendorAsync(id, ct);
        b.SendQuote(r.Amount, r.Message?.Trim(), r.ValidUntil, CurrentUser.RequireUserId(), UtcNow);
        notifications.Notify(b.CustomerId, NotificationType.Quote, "You have a new quote", $"{b.Reference}: LKR {r.Amount:N0}, valid until {r.ValidUntil:d MMM}", $"/customer/bookings/{b.Id}");
        await Db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<BookingDto> AcceptAsync(Guid id, CancellationToken ct)
    {
        var b = await AsCustomerAsync(id, ct);
        // A vendor-made booking holds the date only once confirmed, so the date must still be free
        if (b.IsVendorProposal && await IsBookedAsync(b.VendorId, b.EventDate, b.Id, ct))
            throw new ConflictException("Sorry, this date has just been booked by someone else. Ask the vendor for another date.");
        b.AcceptQuote(CurrentUser.RequireUserId(), UtcNow);
        var vendor = await Db.Vendors.FirstAsync(v => v.Id == b.VendorId, ct);
        if (b.ListingId is { } lid) await Db.Listings.Where(l => l.Id == lid).ExecuteUpdateAsync(s => s.SetProperty(l => l.BookingCount, l => l.BookingCount + 1), ct);
        notifications.Notify(vendor.OwnerUserId, NotificationType.Booking, "Quote accepted", $"{b.Reference} is confirmed for {b.EventDate:d MMM yyyy}.", $"/vendor/bookings/{b.Id}");
        await Db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<BookingDto> DeclineAsync(Guid id, ReasonRequest r, CancellationToken ct)
    {
        var b = await AsCustomerAsync(id, ct);
        b.DeclineQuote(CurrentUser.RequireUserId(), r.Reason.Trim(), UtcNow);
        var vendor = await Db.Vendors.FirstAsync(v => v.Id == b.VendorId, ct);
        notifications.Notify(vendor.OwnerUserId, NotificationType.Quote, "Quote declined", $"{b.Reference}: {r.Reason}", $"/vendor/quotes");
        await Db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<BookingDto> StartAsync(Guid id, CancellationToken ct)
    {
        var b = await AsVendorAsync(id, ct);
        b.Start(CurrentUser.RequireUserId(), UtcNow);
        await Db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<BookingDto> CompleteAsync(Guid id, CancellationToken ct)
    {
        var b = await AsVendorAsync(id, ct);
        b.Complete(CurrentUser.RequireUserId(), UtcNow);
        notifications.Notify(b.CustomerId, NotificationType.Review, "How did it go?", "Your booking is complete. Leave a verified review to help others.", "/customer/reviews");
        await gamification.AwardAsync(CurrentUser.RequireUserId(), "booking_completed", b.Id.ToString(), ct);
        await Db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<BookingDto> CancelAsync(Guid id, ReasonRequest r, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var vendorId = await MyVendorIdAsync(ct);
        var b = await Db.Bookings.Include(x => x.StatusHistory).Include(x => x.Vendor).GetOrThrowAsync(id, ct);
        var actor = b.CustomerId == me ? ActorType.Customer : b.VendorId == vendorId ? ActorType.Vendor : CurrentUser.IsAdmin ? ActorType.Admin : throw new ForbiddenException();
        b.Cancel(actor, me, r.Reason.Trim(), UtcNow);
        var recipient = actor == ActorType.Customer ? b.Vendor.OwnerUserId : b.CustomerId;
        notifications.Notify(recipient, NotificationType.Booking, "Booking cancelled", $"{b.Reference}: {r.Reason}", actor == ActorType.Customer ? "/vendor/bookings" : "/customer/bookings");
        if (actor == ActorType.Admin) notifications.Notify(b.Vendor.OwnerUserId, NotificationType.Booking, "Booking cancelled", $"{b.Reference}: {r.Reason}", "/vendor/bookings");
        await Db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    /// <summary>Hides a closed booking from lists. Open bookings must be cancelled first so the other party is told.</summary>
    public Task DeleteAsync(Guid id, string? reason, CancellationToken ct)
    {
        var me = CurrentUser.UserId;
        return SoftDeleteAsync<Booking>(id, reason, b =>
        {
            if (b.Status is not (BookingStatus.Completed or BookingStatus.Cancelled or BookingStatus.Declined))
                throw new BusinessRuleException("Cancel this booking before removing it.");
            return Require(b.CustomerId == me);
        }, ct);
    }

    // ---------- helpers ----------

    private static IQueryable<Booking> Filter(IQueryable<Booking> query, BookingQuery q)
    {
        if (q.Status is { } status) query = query.Where(b => b.Status == status);
        if (string.Equals(q.Stage, "quotes", StringComparison.OrdinalIgnoreCase)) query = query.Where(b => QuoteStages.Contains(b.Status));
        if (string.Equals(q.Stage, "bookings", StringComparison.OrdinalIgnoreCase)) query = query.Where(b => !QuoteStages.Contains(b.Status));
        if (q.From is { } from) query = query.Where(b => b.EventDate >= from);
        if (q.To is { } to) query = query.Where(b => b.EventDate <= to);
        if (!string.IsNullOrWhiteSpace(q.Search)) query = query.Where(b => b.Reference.Contains(q.Search) || b.Vendor.Name.Contains(q.Search) || b.Customer.Name.Contains(q.Search));
        return (q.SortBy?.ToLowerInvariant()) switch
        {
            "eventdate" => query.OrderByKey(b => b.EventDate, q.Descending),
            _ => query.OrderByDescending(b => b.CreatedAtUtc),
        };
    }

    private IQueryable<BookingDto> Project(IQueryable<Booking> query)
    {
        var today = Today;
        return query.Select(b => new BookingDto(
            b.Id, b.Reference, b.CustomerId, b.Customer.Name, b.VendorId, b.Vendor.Name, b.Vendor.Slug, b.ListingId, b.Listing != null ? b.Listing.Title : null, b.Tier,
            b.CustomerEventId, b.CategoryId, b.Category.Name, b.EventDate, b.Location, b.Guests, b.Requirements, b.Status,
            b.QuoteAmount == null ? null : new QuoteDto(b.QuoteAmount.Value, b.QuoteMessage, b.QuoteValidUntil!.Value, b.QuotedAtUtc!.Value, b.QuoteValidUntil < today),
            b.CancelReason, b.Status == BookingStatus.Completed && !Db.Reviews.Any(r => r.BookingId == b.Id), b.CreatedAtUtc,
            b.StatusHistory.OrderBy(h => h.CreatedAtUtc).Select(h => new BookingHistoryDto(h.Status, h.Actor, h.Note, h.CreatedAtUtc)).ToList(),
            // Contact details stay private during the quote stage; once the customer accepts, the vendor can reach them directly
            b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress || b.Status == BookingStatus.Completed
                ? new BookingContactDto(b.Customer.Email, b.Customer.PhoneNumber, b.Customer.Location)
                : null));
    }

    private async Task<Booking> AsVendorAsync(Guid id, CancellationToken ct)
    {
        var vendorId = await MyVendorIdAsync(ct);
        var b = await Db.Bookings.Include(x => x.StatusHistory).GetOrThrowAsync(id, ct);
        if (b.VendorId != vendorId) throw new ForbiddenException("Only the vendor for this booking can do this.");
        return b;
    }

    private Task<bool> IsBookedAsync(Guid vendorId, DateOnly date, Guid? except, CancellationToken ct) =>
        Db.Bookings.AnyAsync(b => b.VendorId == vendorId && b.EventDate == date && b.Id != except
            && (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress), ct);

    /// <summary>
    /// The active customer account with this contact number (spaces, dashes and the +94 / 0 prefix ignored).
    /// If several accounts share the number, the name (full or first) picks one; without a match the newest account is used.
    /// </summary>
    private async Task<User?> FindCustomerAsync(string phone, string? name, CancellationToken ct)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        var tail = digits.Length > 9 ? digits[^9..] : digits;
        var candidates = await Db.Users
            .Where(u => u.Status == AccountStatus.Active && u.PhoneNumber != null && u.UserRoles.Any(ur => ur.Role.Name == RoleNames.Customer))
            .Where(u => u.PhoneNumber!.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "").EndsWith(tail))
            .OrderByDescending(u => u.CreatedAtUtc).Take(20).ToListAsync(ct);
        if (candidates.Count <= 1 || string.IsNullOrWhiteSpace(name)) return candidates.FirstOrDefault();
        static string Norm(string s) => string.Join(' ', s.Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var wanted = Norm(name);
        return candidates.FirstOrDefault(u => Norm(u.Name) == wanted)
            ?? candidates.FirstOrDefault(u => Norm(u.Name).Split(' ')[0] == wanted.Split(' ')[0])
            ?? candidates[0];
    }

    private async Task<Booking> AsCustomerAsync(Guid id, CancellationToken ct)
    {
        var b = await Db.Bookings.Include(x => x.StatusHistory).GetOrThrowAsync(id, ct);
        if (b.CustomerId != CurrentUser.RequireUserId()) throw new ForbiddenException("Only the customer for this booking can do this.");
        return b;
    }
}
