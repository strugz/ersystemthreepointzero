namespace ERFWeb.Domain.Support;

/// <summary>
/// Screenshots sent with a new concern. They go only as attachments of the IMS email and are never stored, so
/// these checks are all that stands between an upload and the mail server.
/// </summary>
public static class SupportScreenshotRules
{
    public const int MaxCount = 3;

    /// <summary>The SPA shrinks a screenshot to a ~1600 px JPEG first, so a real one is far below this.</summary>
    public const int MaxBytes = 2 * 1024 * 1024;

    public const string TooManyMessage = "Attach at most 3 screenshots.";
    public const string TooLargeMessage = "Each screenshot must be at most 2 MB.";

    /// <summary>The image type read from the file's first bytes (the declared type is ignored); null for anything else.</summary>
    public static string? ContentTypeOf(byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        ReadOnlySpan<byte> b = content;
        if (b.Length >= 8 && b[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return "image/png";
        }

        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (b.Length >= 12 && b[..4].SequenceEqual("RIFF"u8) && b[8..12].SequenceEqual("WEBP"u8))
        {
            return "image/webp";
        }

        return null;
    }

    /// <summary>Null when the screenshots can be sent; otherwise why not.</summary>
    public static string? Error(IReadOnlyList<byte[]> screenshots)
    {
        ArgumentNullException.ThrowIfNull(screenshots);
        if (screenshots.Count > MaxCount)
        {
            return TooManyMessage;
        }

        if (screenshots.Any(s => s.Length > MaxBytes))
        {
            return TooLargeMessage;
        }

        return screenshots.Any(s => ContentTypeOf(s) is null)
            ? "Screenshots must be PNG, JPEG or WebP images."
            : null;
    }

    /// <summary><c>SUP-2026-000012-screenshot-1.jpg</c>.</summary>
    public static string FileName(string referenceNo, int number, string contentType)
    {
        var extension = contentType switch
        {
            "image/png" => "png",
            "image/webp" => "webp",
            _ => "jpg",
        };
        return $"{referenceNo}-screenshot-{number}.{extension}";
    }
}
