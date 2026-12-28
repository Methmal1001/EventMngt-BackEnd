using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Vendors;
using EventMngt.Domain.Enums;

namespace EventMngt.Domain.Entities.Billing;

/// <summary>Vendor invoices for membership and advertising. Payment is recorded by an admin; no card payments are processed.</summary>
public class Invoice : BaseEntity
{
    public string Number { get; set; } = string.Empty;
    public Guid VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
    public InvoiceKind Kind { get; set; }
    public string Description { get; set; } = string.Empty;
    public BillingCycle BillingCycle { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public decimal Amount { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Unpaid;
    public DateOnly DueDate { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public string? PaymentNote { get; set; }
    public string? VoidReason { get; set; }
    public Guid? ReferenceId { get; set; }
    /// <summary>Membership invoices: the plan that starts once this invoice is paid.</summary>
    public MembershipPlan? Plan { get; set; }
}
