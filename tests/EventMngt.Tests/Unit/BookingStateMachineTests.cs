using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Bookings;
using EventMngt.Domain.Enums;

namespace EventMngt.Tests.Unit;

public class BookingStateMachineTests
{
    private static readonly DateTime Now = new(2027, 1, 10, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Vendor = Guid.NewGuid(), Customer = Guid.NewGuid();

    [Fact]
    public void Happy_path_records_every_step()
    {
        var b = new Booking();
        b.SendQuote(150_000, "Here you go", new DateOnly(2027, 2, 1), Vendor, Now);
        b.AcceptQuote(Customer, Now);
        b.Start(Vendor, Now);
        b.Complete(Vendor, Now);

        Assert.Equal(BookingStatus.Completed, b.Status);
        Assert.Equal([BookingStatus.Quoted, BookingStatus.Confirmed, BookingStatus.InProgress, BookingStatus.Completed], b.StatusHistory.Select(h => h.Status));
    }

    [Fact]
    public void Cannot_accept_without_a_quote() =>
        Assert.Throws<BusinessRuleException>(() => new Booking().AcceptQuote(Customer, Now));

    [Fact]
    public void Cannot_accept_an_expired_quote()
    {
        var b = new Booking();
        b.SendQuote(1000, null, new DateOnly(2027, 1, 11), Vendor, Now);
        Assert.Throws<BusinessRuleException>(() => b.AcceptQuote(Customer, Now.AddDays(3)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Quote_amount_must_be_positive(decimal amount) =>
        Assert.Throws<BusinessRuleException>(() => new Booking().SendQuote(amount, null, new DateOnly(2027, 2, 1), Vendor, Now));

    [Fact]
    public void Closed_booking_cannot_be_cancelled()
    {
        var b = new Booking();
        b.Cancel(ActorType.Customer, Customer, "Change of plans", Now);
        Assert.Throws<BusinessRuleException>(() => b.Cancel(ActorType.Customer, Customer, "Again", Now));
    }

    [Fact]
    public void Cancel_needs_a_reason() =>
        Assert.Throws<BusinessRuleException>(() => new Booking().Cancel(ActorType.Customer, Customer, " ", Now));

    [Fact]
    public void Pending_booking_cannot_be_completed() =>
        Assert.Throws<BusinessRuleException>(() => new Booking().Complete(Vendor, Now));
}
