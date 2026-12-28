using System.Security.Cryptography;
using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Billing;
using EventMngt.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace EventMngt.Api.Controllers;

/// <summary>
/// Offline payments. There is no payment gateway: the vendor pays by bank transfer or deposit and uploads the slip (image or PDF);
/// an admin checks it by hand, normally within two working days, and approves or rejects it.
/// Proof files are stored outside wwwroot and are only served to the vendor who sent them and to admins.
/// </summary>
[Route("api/v{version:apiVersion}/payments")]
[Authorize]
public sealed class PaymentsController(IPaymentService payments, IWebHostEnvironment env, IOptions<PaymentOptions> options) : ApiControllerBase
{
    private const long MaxProofBytes = 10 * 1024 * 1024;

    private static readonly Dictionary<string, (string ContentType, byte[] Signature)> ProofTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = ("image/jpeg", [0xFF, 0xD8, 0xFF]),
        [".jpeg"] = ("image/jpeg", [0xFF, 0xD8, 0xFF]),
        [".png"] = ("image/png", [0x89, 0x50, 0x4E, 0x47]),
        [".webp"] = ("image/webp", [0x52, 0x49, 0x46, 0x46]),
        [".pdf"] = ("application/pdf", [0x25, 0x50, 0x44, 0x46]),
    };

    private string StorageRoot => Path.GetFullPath(Path.Combine(env.ContentRootPath, options.Value.ProofStoragePath));

    /// <summary>Where to pay, the plan prices and how long the review takes. Public, so it can be shown before signing up.</summary>
    [HttpGet("instructions"), AllowAnonymous]
    public ActionResult<ApiResponse<PaymentInstructionsDto>> Instructions() => Success(payments.Instructions());

    /// <summary>Send a payment proof (multipart: the form fields plus "file", a JPG, PNG, WEBP or PDF up to 10 MB).</summary>
    [HttpPost, Authorize(Roles = RoleNames.Vendor)]
    [EnableRateLimiting(RateLimits.Uploads)]
    [RequestSizeLimit(MaxProofBytes + 1024 * 1024)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ApiResponse<PaymentSubmissionDto>>> Submit([FromForm] SubmitPaymentRequest request, IFormFile? file, CancellationToken ct)
    {
        var proof = await StoreAsync(file, ct);
        try
        {
            return CreatedData(await payments.SubmitAsync(request, proof, ct), "Payment proof received. We'll check it within the review time.");
        }
        catch
        {
            System.IO.File.Delete(Path.Combine(StorageRoot, proof.StoragePath)); // nothing was saved, so don't keep the file
            throw;
        }
    }

    [HttpGet("mine"), Authorize(Roles = RoleNames.Vendor)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PaymentSubmissionDto>>>> Mine(CancellationToken ct) => Success(await payments.MineAsync(ct));

    /// <summary>Review queue: pending proofs first, the nearest deadline at the top.</summary>
    [HttpGet, Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<PagedResult<PaymentSubmissionDto>>>> List([FromQuery] PaymentQuery query, CancellationToken ct) => Success(await payments.ListAsync(query, ct));

    /// <summary>Full record (vendor, invoice and proof details) for review and printing. Admins, or the vendor who sent it.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<PaymentRecordDto>>> Get(Guid id, CancellationToken ct) => Success(await payments.GetAsync(id, ct));

    /// <summary>The proof file itself. Admins, or the vendor who sent it.</summary>
    [HttpGet("{id:guid}/proof")]
    [Produces("application/octet-stream")]
    public async Task<IActionResult> Proof(Guid id, CancellationToken ct)
    {
        var file = await payments.ProofAsync(id, ct);
        var path = Path.GetFullPath(Path.Combine(StorageRoot, file.StoragePath));
        if (!path.StartsWith(StorageRoot, StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(path)) throw new NotFoundException("Proof file", id);
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.ContentDisposition = $"inline; filename=\"{Uri.EscapeDataString(file.FileName)}\"";
        return PhysicalFile(path, file.ContentType);
    }

    [HttpPost("{id:guid}/approve"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<PaymentRecordDto>>> Approve(Guid id, ApprovePaymentRequest request, CancellationToken ct) =>
        Success(await payments.ApproveAsync(id, request, ct), "Payment approved.");

    [HttpPost("{id:guid}/reject"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<PaymentRecordDto>>> Reject(Guid id, RejectPaymentRequest request, CancellationToken ct) =>
        Success(await payments.RejectAsync(id, request, ct), "Payment proof rejected.");

    /// <summary>Checks type, size and file signature, then saves the file with a random name and returns its SHA-256.</summary>
    private async Task<StoredProof> StoreAsync(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) throw RequestValidationException.For("file", "Attach your payment slip or receipt (image or PDF).");
        var ext = Path.GetExtension(file.FileName);
        if (!ProofTypes.TryGetValue(ext, out var rule)) throw RequestValidationException.For("file", "Use a JPG, PNG, WEBP image or a PDF.");
        if (file.Length > MaxProofBytes) throw RequestValidationException.For("file", "The file is too large (max 10 MB).");

        await using var stream = file.OpenReadStream();
        var head = new byte[rule.Signature.Length];
        var read = await stream.ReadAsync(head, ct);
        if (read < head.Length || !head.AsSpan().SequenceEqual(rule.Signature)) throw RequestValidationException.For("file", "The file content doesn't match its type.");
        stream.Position = 0;

        var now = DateTime.UtcNow;
        var relative = Path.Combine(now.ToString("yyyy"), now.ToString("MM"), $"{Guid.CreateVersion7():N}{ext.ToLowerInvariant()}");
        var full = Path.Combine(StorageRoot, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        string hash;
        await using (var target = System.IO.File.Create(full))
        using (var sha = SHA256.Create())
        {
            await using (var crypto = new CryptoStream(target, sha, CryptoStreamMode.Write, leaveOpen: true))
                await stream.CopyToAsync(crypto, ct);
            hash = Convert.ToHexStringLower(sha.Hash!);
        }
        var name = Path.GetFileName(file.FileName);
        return new StoredProof(relative.Replace('\\', '/'), name.Length > 200 ? name[^200..] : name, rule.ContentType, file.Length, hash);
    }
}
