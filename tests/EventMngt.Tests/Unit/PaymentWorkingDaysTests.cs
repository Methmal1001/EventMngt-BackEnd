using EventMngt.Application.Features.Billing;

namespace EventMngt.Tests.Unit;

/// <summary>Payment proofs are reviewed within two working days (Monday to Friday, Sri Lanka time).</summary>
public sealed class PaymentWorkingDaysTests
{
    private static readonly TimeZoneInfo Colombo = WorkingDays.Zone("Asia/Colombo");

    private static DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, Colombo);

    [Theory]
    // submitted (Colombo time)  → due at the end of
    [InlineData("2026-12-28 10:00", "2026-12-30")] // Monday → Wednesday
    [InlineData("2027-01-01 16:00", "2027-01-05")] // Friday → Tuesday
    [InlineData("2027-01-02 09:00", "2027-01-05")] // Saturday → Tuesday
    [InlineData("2027-01-03 23:30", "2027-01-05")] // Sunday late → Tuesday
    [InlineData("2027-01-06 00:10", "2027-01-08")] // Wednesday just after midnight → Friday
    public void Due_at_end_of_second_working_day(string submittedLocal, string dueDate)
    {
        var submittedUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.Parse(submittedLocal), Colombo);
        var due = Local(WorkingDays.DueUtc(submittedUtc, 2, Colombo));
        Assert.Equal(DateTime.Parse(dueDate).Date, due.Date);
        Assert.Equal(23, due.Hour);
        Assert.Equal(59, due.Minute);
    }
}
