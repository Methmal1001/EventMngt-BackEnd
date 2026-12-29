using System.Security.Cryptography;
using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Billing;
using ImageMagick;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventMngt.Infrastructure.Services;

/// <summary>
/// Saves payment slips in the slip folder (Payments:ProofStoragePath), always as PDF.
/// Images of any common type are converted with Magick.NET: one A4-sized page per image (every page of a multi-page TIFF),
/// turned upright from the camera's orientation, transparency flattened onto white. PDFs are stored as sent.
/// </summary>
public sealed class PaymentProofStorage(IOptions<PaymentOptions> options, IHostEnvironment env, ILogger<PaymentProofStorage> logger) : IPaymentProofStorage
{
    // A4 at 200 dpi: large enough to read a slip, small enough to keep the PDF light
    private const int PageWidth = 1654, PageHeight = 2339, Dpi = 200, MaxPages = 20;

    private static readonly Dictionary<string, MagickFormat> ReadFormats = new()
    {
        ["image/jpeg"] = MagickFormat.Jpeg,
        ["image/png"] = MagickFormat.Png,
        ["image/gif"] = MagickFormat.Gif,
        ["image/webp"] = MagickFormat.WebP,
        ["image/bmp"] = MagickFormat.Bmp,
        ["image/tiff"] = MagickFormat.Tiff,
        ["image/heic"] = MagickFormat.Heic,
        ["image/heif"] = MagickFormat.Heif,
        ["image/avif"] = MagickFormat.Avif,
    };

    static PaymentProofStorage()
    {
        // Refuse "decompression bombs": tiny files that claim huge pixel sizes
        ResourceLimits.Width = 20_000;
        ResourceLimits.Height = 20_000;
    }

    private string Root => Path.GetFullPath(Path.Combine(env.ContentRootPath, options.Value.ProofStoragePath));
    private string LegacyRoot => Path.GetFullPath(Path.Combine(env.ContentRootPath, options.Value.LegacyProofStoragePath));

    public async Task<StoredProof> SaveAsPdfAsync(ProofUpload upload, string baseName, CancellationToken ct)
    {
        var pdf = upload.ContentType == PaymentProofFiles.Pdf ? upload.Content : ToPdf(upload);

        Directory.CreateDirectory(Root);
        var safe = string.Concat(baseName.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_'));
        var name = $"{safe}.pdf";
        for (var n = 2; File.Exists(Path.Combine(Root, name)); n++) name = $"{safe}_{n}.pdf";

        await using (var file = new FileStream(Path.Combine(Root, name), FileMode.CreateNew, FileAccess.Write))
            await file.WriteAsync(pdf, ct);
        return new StoredProof(name, PaymentProofFiles.Pdf, pdf.LongLength, Convert.ToHexStringLower(SHA256.HashData(pdf)));
    }

    private byte[] ToPdf(ProofUpload upload)
    {
        if (!ReadFormats.TryGetValue(upload.ContentType, out var format)) throw RequestValidationException.For("file", PaymentProofFiles.AllowedMessage);
        try
        {
            // The format is fixed to the detected one, so Magick never guesses from the content (no SVG, MVG or other script-like formats)
            using var frames = new MagickImageCollection(upload.Content, new MagickReadSettings { Format = format });
            if (frames.Count == 0) throw new MagickCorruptImageErrorException("No image");
            // Animated GIF or WEBP: only the first frame is the slip
            var keep = format is MagickFormat.Gif or MagickFormat.WebP ? 1 : Math.Min(frames.Count, MaxPages);
            using var pages = new MagickImageCollection();
            for (var i = 0; i < keep; i++)
            {
                var page = (MagickImage)frames[i].Clone();
                page.AutoOrient();
                page.BackgroundColor = MagickColors.White;
                page.Alpha(AlphaAction.Remove);
                page.ColorSpace = ColorSpace.sRGB;
                page.Strip();
                // Landscape photos stay landscape; only ever shrink to fit the page
                var (w, h) = page.Width > page.Height ? (PageHeight, PageWidth) : (PageWidth, PageHeight);
                if (page.Width > w || page.Height > h) page.Resize(new MagickGeometry((uint)w, (uint)h) { Greater = true });
                page.Density = new Density(Dpi, Dpi, DensityUnit.PixelsPerInch);
                page.Settings.Compression = CompressionMethod.JPEG;
                page.Quality = 88;
                page.Format = MagickFormat.Pdf;
                pages.Add(page);
            }
            return pages.ToByteArray(MagickFormat.Pdf);
        }
        catch (MagickException ex)
        {
            logger.LogWarning(ex, "Payment slip {FileName} ({ContentType}) could not be converted to PDF", upload.FileName, upload.ContentType);
            throw RequestValidationException.For("file", "This image couldn't be read. Take a new photo or scan of the slip, or upload it as a PDF.");
        }
    }

    public string? FullPath(string storagePath)
    {
        foreach (var root in new[] { Root, LegacyRoot }.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var full = Path.GetFullPath(Path.Combine(root, storagePath));
            if (full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && File.Exists(full)) return full;
        }
        return null;
    }

    public void Delete(string storagePath)
    {
        if (FullPath(storagePath) is { } full) File.Delete(full);
    }
}
