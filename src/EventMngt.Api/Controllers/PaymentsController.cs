using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Billing;
using EventMngt.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EventMngt.Api.Controllers;

/// <summary>
/// Offline payments. There is no payment gateway: the vendor pays by bank transfer or deposit and uploads the slip (image or PDF);
/// an admin checks it by hand, normally within two working days, and approves or rejects it.
/// Slips are saved as PDFs in the private slip folder (Payments:ProofStoragePath) and are only served to the vendor who sent them and to admins.
/// </summary>
[Route("api/v{version:apiVersion}/payments")]
[Authorize]
public sealed class PaymentsController(IPaymentService payments) : ApiControllerBase
{
    /// <summary>Where to pay, the plan prices and how long the review takes. Public, so it can be shown before signing up.</summary>
    [HttpGet("instructions"), AllowAnonymous]
    public ActionResult<ApiResponse<PaymentInstructionsDto>> Instructions() => Success(payments.Instructions());

    /// <summary>
    /// Send a payment proof (multipart: the form fields plus "file", any common image type or a PDF, up to 10 MB).
    /// The real type is read from the content, so a misnamed file still works. Images are converted to PDF; the slip is saved as
    /// "{reference}_{invoice}.pdf" in the slip folder and its URL is stored with the record.
    /// </summary>
    [HttpPost, Authorize(Roles = RoleNames.Vendor)]
    [EnableRateLimiting(RateLimits.Uploads)]
    [RequestSizeLimit(PaymentProofFiles.MaxBytes + 1024 * 1024)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ApiResponse<PaymentSubmissionDto>>> Submit([FromForm] SubmitPaymentRequest request, IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) throw RequestValidationException.For("file", "Attach your payment slip or receipt (image or PDF).");
        if (file.Length > PaymentProofFiles.MaxBytes) throw RequestValidationException.For("file", "The file is too large (max 10 MB).");

        var content = new byte[file.Length];
        await using (var stream = file.OpenReadStream())
            await stream.ReadExactlyAsync(content, ct);
        var type = PaymentProofFiles.Detect(content.AsSpan(0, (int)Math.Min(content.Length, 1024)))
            ?? throw RequestValidationException.For("file", $"This file isn't an image or a PDF. {PaymentProofFiles.AllowedMessage}");

        var name = Path.GetFileName(file.FileName);
        var upload = new ProofUpload(content, name.Length > 200 ? name[^200..] : name, type);
        var apiUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        return CreatedData(await payments.SubmitAsync(request, upload, apiUrl, ct), "Payment proof received. We'll check it within the review time.");
    }

    [HttpGet("mine"), Authorize(Roles = RoleNames.Vendor)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PaymentSubmissionDto>>>> Mine(CancellationToken ct) => Success(await payments.MineAsync(ct));

    /// <summary>Review queue: pending proofs first, the nearest deadline at the top.</summary>
    [HttpGet, Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<PagedResult<PaymentSubmissionDto>>>> List([FromQuery] PaymentQuery query, CancellationToken ct) => Success(await payments.ListAsync(query, ct));

    /// <summary>Full record (vendor, invoice and proof details) for review and printing. Admins, or the vendor who sent it.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<PaymentRecordDto>>> Get(Guid id, CancellationToken ct) => Success(await payments.GetAsync(id, ct));

    /// <summary>The stored slip (PDF). Admins, or the vendor who sent it. This is the address saved as the record's proof URL.</summary>
    [HttpGet("{id:guid}/proof")]
    [Produces("application/octet-stream")]
    public async Task<IActionResult> Proof(Guid id, CancellationToken ct)
    {
        var file = await payments.ProofAsync(id, ct);
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.ContentDisposition = $"inline; filename=\"{Uri.EscapeDataString(file.FileName)}\"";
        return PhysicalFile(file.FullPath, file.ContentType);
    }

    [HttpPost("{id:guid}/approve"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<PaymentRecordDto>>> Approve(Guid id, ApprovePaymentRequest request, CancellationToken ct) =>
        Success(await payments.ApproveAsync(id, request, ct), "Payment approved.");

    [HttpPost("{id:guid}/reject"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<PaymentRecordDto>>> Reject(Guid id, RejectPaymentRequest request, CancellationToken ct) =>
        Success(await payments.RejectAsync(id, request, ct), "Payment proof rejected.");
}
