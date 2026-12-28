namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// Safely reads uploaded files into memory with a size limit.
/// </summary>
public static class FormFileHelper
{
    public static async Task<byte[]> ReadBytesAsync(
        IFormFile file,
        int maxBytes,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(file);

        if (file.Length <= 0)
        {
            throw new ArgumentException("Uploaded file is empty.", nameof(file));
        }

        if (file.Length > maxBytes)
        {
            throw new ArgumentException(
                $"Uploaded file must be {maxBytes / (1024 * 1024)} MB or smaller.",
                nameof(file));
        }

        using MemoryStream stream = new MemoryStream((int)file.Length);
        await file.CopyToAsync(stream, cancellationToken);
        return stream.ToArray();
    }
}
