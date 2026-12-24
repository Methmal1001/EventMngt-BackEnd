using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EventMngt.Api.Controllers;

public sealed record UploadResult(string Url, string FileName, string ContentType, long SizeBytes);

/// <summary>File uploads (images, short videos, PDFs). Files are checked by extension, size and file signature, and saved with a random name.</summary>
[Route("api/v{version:apiVersion}/uploads")]
[Authorize]
[EnableRateLimiting(RateLimits.Uploads)]
public sealed class UploadsController(IWebHostEnvironment env) : ApiControllerBase
{
    private const long MaxImageBytes = 10 * 1024 * 1024;
    private const long MaxVideoBytes = 100 * 1024 * 1024;
    private const long MaxDocumentBytes = 10 * 1024 * 1024;

    private static readonly Dictionary<string, (string ContentType, long Max, byte[][] Signatures)> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = ("image/jpeg", MaxImageBytes, [[0xFF, 0xD8, 0xFF]]),
        [".jpeg"] = ("image/jpeg", MaxImageBytes, [[0xFF, 0xD8, 0xFF]]),
        [".png"] = ("image/png", MaxImageBytes, [[0x89, 0x50, 0x4E, 0x47]]),
        [".webp"] = ("image/webp", MaxImageBytes, [[0x52, 0x49, 0x46, 0x46]]),
        [".gif"] = ("image/gif", MaxImageBytes, [[0x47, 0x49, 0x46, 0x38]]),
        [".mp4"] = ("video/mp4", MaxVideoBytes, []),
        [".webm"] = ("video/webm", MaxVideoBytes, [[0x1A, 0x45, 0xDF, 0xA3]]),
        [".pdf"] = ("application/pdf", MaxDocumentBytes, [[0x25, 0x50, 0x44, 0x46]]),
    };

    /// <summary>Upload one file (multipart field "file"). Returns the URL to store on a listing, profile or message.</summary>
    [HttpPost]
    [RequestSizeLimit(MaxVideoBytes + 1024 * 1024)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ApiResponse<UploadResult>>> Upload(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) throw RequestValidationException.For("file", "Choose a file to upload.");
        var ext = Path.GetExtension(file.FileName);
        if (!Allowed.TryGetValue(ext, out var rule))
            throw RequestValidationException.For("file", $"This file type isn't allowed. Use: {string.Join(", ", Allowed.Keys)}.");
        if (file.Length > rule.Max)
            throw RequestValidationException.For("file", $"The file is too large (max {rule.Max / 1024 / 1024} MB).");

        await using var stream = file.OpenReadStream();
        var head = new byte[12];
        var read = await stream.ReadAsync(head, ct);
        var ok = ext.Equals(".mp4", StringComparison.OrdinalIgnoreCase)
            ? read >= 8 && head[4] == 'f' && head[5] == 't' && head[6] == 'y' && head[7] == 'p'
            : rule.Signatures.Any(sig => read >= sig.Length && head.AsSpan(0, sig.Length).SequenceEqual(sig));
        if (!ok) throw RequestValidationException.For("file", "The file content doesn't match its type.");
        stream.Position = 0;

        var now = DateTime.UtcNow;
        var relativeDir = Path.Combine("uploads", now.ToString("yyyy"), now.ToString("MM"));
        var root = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
        var dir = Path.Combine(root, relativeDir);
        Directory.CreateDirectory(dir);
        var name = $"{Guid.CreateVersion7():N}{ext.ToLowerInvariant()}";
        await using (var target = System.IO.File.Create(Path.Combine(dir, name)))
            await stream.CopyToAsync(target, ct);

        var url = $"{Request.Scheme}://{Request.Host}/{relativeDir.Replace('\\', '/')}/{name}";
        return CreatedData(new UploadResult(url, Path.GetFileName(file.FileName), rule.ContentType, file.Length));
    }
}
