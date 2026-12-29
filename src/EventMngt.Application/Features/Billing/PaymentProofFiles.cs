namespace EventMngt.Application.Features.Billing;

/// <summary>A payment slip as uploaded, after its real type was read from its content.</summary>
public sealed record ProofUpload(byte[] Content, string FileName, string ContentType);

/// <summary>The slip after it was saved as a PDF.</summary>
public sealed record StoredProof(string StoragePath, string ContentType, long SizeBytes, string Sha256);

/// <summary>Saves payment slips as PDFs in the private slip folder (Payments:ProofStoragePath).</summary>
public interface IPaymentProofStorage
{
    /// <summary>Converts images to PDF (PDFs are kept as sent) and saves the file as "{baseName}.pdf".</summary>
    Task<StoredProof> SaveAsPdfAsync(ProofUpload upload, string baseName, CancellationToken ct);

    /// <summary>Full path of a stored slip, or null if it is missing or outside the slip folders.</summary>
    string? FullPath(string storagePath);

    void Delete(string storagePath);
}

/// <summary>Accepted slip types, recognised from the first bytes of the file. The file name and the browser's type are not trusted.</summary>
public static class PaymentProofFiles
{
    public const long MaxBytes = 10 * 1024 * 1024;
    public const string Pdf = "application/pdf";
    public const string AllowedMessage = "Use an image (JPG, PNG, WEBP, GIF, BMP, TIFF, HEIC or AVIF) or a PDF.";

    /// <summary>
    /// The real type of the file, or null when it isn't an image or a PDF. A JPEG saved as "slip.png" is still a JPEG.
    /// SVG is not accepted: it can carry scripts.
    /// </summary>
    public static string? Detect(ReadOnlySpan<byte> h)
    {
        if (At(h, 0, 0xFF, 0xD8, 0xFF)) return "image/jpeg";
        if (At(h, 0, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A)) return "image/png";
        if (Ascii(h, 0, "GIF87a") || Ascii(h, 0, "GIF89a")) return "image/gif";
        if (Ascii(h, 0, "RIFF") && Ascii(h, 8, "WEBP")) return "image/webp";
        if (Ascii(h, 0, "BM") && h.Length >= 26) return "image/bmp";
        if (At(h, 0, 0x49, 0x49, 0x2A, 0x00) || At(h, 0, 0x4D, 0x4D, 0x00, 0x2A)) return "image/tiff";
        if (Ascii(h, 4, "ftyp") && h.Length >= 12)
        {
            var brand = System.Text.Encoding.ASCII.GetString(h.Slice(8, 4));
            if (brand is "avif" or "avis") return "image/avif";
            if (brand is "heic" or "heix" or "heim" or "heis" or "hevc" or "hevx") return "image/heic";
            if (brand is "mif1" or "msf1") return "image/heif";
        }
        // PDF readers accept a little junk before the header, within the first 1 KB
        var pdf = h.IndexOf("%PDF-"u8);
        if (pdf >= 0 && pdf < 1024) return Pdf;
        return null;
    }

    private static bool At(ReadOnlySpan<byte> h, int offset, params byte[] sig) => h.Length >= offset + sig.Length && h.Slice(offset, sig.Length).SequenceEqual(sig);
    private static bool Ascii(ReadOnlySpan<byte> h, int offset, string text) => At(h, offset, System.Text.Encoding.ASCII.GetBytes(text));
}
