namespace Tenure.Api.Common.Files;

/// <summary>
/// The allowed content, detected from the first bytes (04-security.md SEC-54, HOST-63), never from
/// the extension or the declared type. An Excel workbook is a zip package: it is detected for the
/// employee import and its sample (PPL-50, DEMO-45) and is never a document or a picture (X-61).
/// </summary>
public static class FileContent
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public const string Jpeg = "image/jpeg";
    public const string Png = "image/png";
    public const string WebP = "image/webp";
    public const string Pdf = "application/pdf";
    public const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public static bool IsPicture(string contentType) => contentType is Jpeg or Png or WebP;

    /// <summary>What a document, receipt or other attachment may be (X-61).</summary>
    public static bool IsDocument(string contentType) =>
        IsPicture(contentType) || contentType is Pdf;

    /// <summary>The detected type of the leading bytes, or null when it is not one Tenure accepts.</summary>
    public static string? Detect(ReadOnlySpan<byte> head)
    {
        if (head.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
        {
            return Jpeg;
        }

        if (head.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return Png;
        }

        if (
            head.Length >= 12
            && head[..4].SequenceEqual("RIFF"u8)
            && head[8..12].SequenceEqual("WEBP"u8)
        )
        {
            return WebP;
        }

        if (head.StartsWith("%PDF-"u8))
        {
            return Pdf;
        }

        // The local file header of a zip package, which every .xlsx workbook is.
        return head.StartsWith((ReadOnlySpan<byte>)[0x50, 0x4B, 0x03, 0x04]) ? Xlsx : null;
    }
}
