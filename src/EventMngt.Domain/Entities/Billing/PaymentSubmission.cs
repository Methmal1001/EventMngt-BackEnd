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

    /// <summary>Stored PDF, relative to Payments:ProofStoragePath, named after the proof reference and invoice (e.g. PAY-2026-00001_INV-2026-00005.pdf).</summary>
    public string ProofStoragePath { get; set; } = string.Empty;
    /// <summary>Address the stored PDF is served from (admins and the sending vendor only).</summary>
    public string? ProofUrl { get; set; }
    /// <summary>Name of the file the vendor uploaded.</summary>
    public string ProofFileName { get; set; } = string.Empty;
    /// <summary>Type of the stored file: application/pdf (images are converted when uploaded).</summary>
    public string ProofContentType { get; set; } = string.Empty;
    /// <summary>Real type of the uploaded file, read from its content (e.g. image/jpeg), before conversion.</summary>
    public string ProofOriginalContentType { get; set; } = string.Empty;
    public long ProofSizeBytes { get; set; }
    /// <summary>SHA-256 of the stored PDF, printed on the approval record so the copy on file can be matched to it.</summary>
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
