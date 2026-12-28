using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Vendors;
using EventMngt.Domain.Enums;

namespace EventMngt.Domain.Entities.Billing;

/// <summary>
/// Proof of an offline payment (bank slip, transfer receipt) for one invoice. There is no payment gateway:
/// an admin checks the proof by hand and approves or rejects it, normally within two working days.
/// The file is kept in private storage and is only served to the vendor who sent it and to admins.
/// </summary>
public class PaymentSubmission : BaseEntity
{
    public string Reference { get; set; } = string.Empty;
    public Guid VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public PaymentPurpose Purpose { get; set; }
    /// <summary>Copied from the invoice when sent, so the record keeps what was asked for.</summary>
    public MembershipPlan? Plan { get; set; }
    public BillingCycle BillingCycle { get; set; }
    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; }
    public DateOnly PaidOn { get; set; }
    public string? BankReference { get; set; }
    public string PayerName { get; set; } = string.Empty;
    public string? PayerNote { get; set; }

    public string ProofStoragePath { get; set; } = string.Empty;
    public string ProofFileName { get; set; } = string.Empty;
    public string ProofContentType { get; set; } = string.Empty;
    public long ProofSizeBytes { get; set; }
    /// <summary>SHA-256 of the file, printed on the approval record so the copy on file can be matched to it.</summary>
    public string ProofSha256 { get; set; } = string.Empty;

    public PaymentReviewStatus Status { get; set; } = PaymentReviewStatus.Pending;
    public DateTime SubmittedAtUtc { get; set; }
    /// <summary>End of the last working day of the review window (weekends are skipped).</summary>
    public DateTime ReviewDueUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public string? ReviewerName { get; set; }
    public string? ReviewNote { get; set; }
}
