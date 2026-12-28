using SkiaSharp;

namespace EduHub.Business;

/// <summary>
/// Validated and compressed proof image ready to store in SQL Server.
/// </summary>
public sealed class ProcessedReceiptImage
{
    public byte[] ImageData { get; init; } = Array.Empty<byte>();

    public string ImageContentType { get; init; } = string.Empty;

    public string OriginalFileName { get; init; } = string.Empty;
}

/// <summary>
/// Validates receipt image bytes and metadata, then compresses JPEG/PNG proofs.
/// Rejects empty, oversized, mislabeled, or invalid image data before storage.
/// </summary>
public static class ReceiptImageProcessor
{
    public const int MaxInputBytes = 10 * 1024 * 1024;
    public const int MaxStoredBytes = 5 * 1024 * 1024;
    public const int MaxDimensionPixels = 1600;
    private const int JpegQuality = 80;

    private static readonly string[] AllowedContentTypes = { "image/jpeg", "image/png" };

    public static ProcessedReceiptImage Process(byte[]? imageData, string? imageContentType, string? originalFileName)
    {
        if (imageData is null || imageData.Length == 0)
        {
            throw new ArgumentException("Receipt image is required.", nameof(imageData));
        }

        if (imageData.Length > MaxInputBytes)
        {
            throw new ArgumentException(
                $"Receipt image must be {MaxInputBytes / (1024 * 1024)} MB or smaller.",
                nameof(imageData));
        }

        string cleanContentType = (imageContentType ?? string.Empty).Trim().ToLowerInvariant();
        if (!AllowedContentTypes.Contains(cleanContentType, StringComparer.Ordinal))
        {
            throw new ArgumentException("Receipt image must be a JPEG or PNG image.", nameof(imageContentType));
        }

        string cleanFileName = ValidateFileName(originalFileName);
        string detectedContentType = DetectContentType(imageData);
        if (detectedContentType != cleanContentType)
        {
            throw new ArgumentException(
                "The receipt file content does not match its declared image type.",
                nameof(imageContentType));
        }

        using SKBitmap? decoded = SKBitmap.Decode(imageData);
        if (decoded is null || decoded.Width < 1 || decoded.Height < 1)
        {
            throw new ArgumentException("Receipt file is not a valid image.", nameof(imageData));
        }

        SKBitmap? resized = null;
        try
        {
            SKBitmap target = decoded;
            if (decoded.Width > MaxDimensionPixels || decoded.Height > MaxDimensionPixels)
            {
                double scale = Math.Min(
                    (double)MaxDimensionPixels / decoded.Width,
                    (double)MaxDimensionPixels / decoded.Height);
                int newWidth = Math.Max(1, (int)Math.Round(decoded.Width * scale));
                int newHeight = Math.Max(1, (int)Math.Round(decoded.Height * scale));

                resized = decoded.Resize(
                    new SKImageInfo(newWidth, newHeight),
                    new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
                if (resized is null)
                {
                    throw new ArgumentException("Receipt image could not be resized.", nameof(imageData));
                }

                target = resized;
            }

            using SKImage image = SKImage.FromBitmap(target);
            SKEncodedImageFormat format = detectedContentType == "image/jpeg"
                ? SKEncodedImageFormat.Jpeg
                : SKEncodedImageFormat.Png;
            using SKData encoded = image.Encode(format, format == SKEncodedImageFormat.Jpeg ? JpegQuality : 100)
                ?? throw new ArgumentException("Receipt image could not be encoded.", nameof(imageData));

            byte[] compressed = encoded.ToArray();
            byte[] finalData = compressed.Length > 0 && compressed.Length < imageData.Length
                ? compressed
                : imageData;

            if (finalData.Length > MaxStoredBytes)
            {
                throw new ArgumentException(
                    $"Compressed receipt image must be {MaxStoredBytes / (1024 * 1024)} MB or smaller.",
                    nameof(imageData));
            }

            return new ProcessedReceiptImage
            {
                ImageData = finalData,
                ImageContentType = detectedContentType,
                OriginalFileName = cleanFileName
            };
        }
        finally
        {
            resized?.Dispose();
        }
    }

    private static string ValidateFileName(string? originalFileName)
    {
        if (string.IsNullOrWhiteSpace(originalFileName))
        {
            throw new ArgumentException("Original file name is required.", nameof(originalFileName));
        }

        string trimmed = originalFileName.Trim();
        if (trimmed.Length > 255)
        {
            throw new ArgumentException("Original file name must be 255 characters or fewer.", nameof(originalFileName));
        }

        int lastSeparator = Math.Max(trimmed.LastIndexOf('/'), trimmed.LastIndexOf('\\'));
        string fileName = lastSeparator >= 0 ? trimmed[(lastSeparator + 1)..] : trimmed;
        if (fileName.Length == 0 || fileName is "." or "..")
        {
            throw new ArgumentException("Original file name is invalid.", nameof(originalFileName));
        }

        if (fileName.Any(char.IsControl))
        {
            throw new ArgumentException("Original file name contains invalid characters.", nameof(originalFileName));
        }

        return fileName;
    }

    private static string DetectContentType(byte[] data)
    {
        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (data.Length >= 8 &&
            data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47 &&
            data[4] == 0x0D && data[5] == 0x0A && data[6] == 0x1A && data[7] == 0x0A)
        {
            return "image/png";
        }

        throw new ArgumentException("Receipt file is not a valid JPEG or PNG image.", nameof(data));
    }
}
