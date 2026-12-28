namespace EduHub.Business;

/// <summary>
/// Central business-layer checks for required text, length, ranges, choices, and paging.
/// Keeps messages consistent and matches the SQL Server column sizes and check constraints.
/// </summary>
public static class InputValidator
{
    public const int MaxPageSize = 200;

    public static string RequireText(string? value, string fieldName, int maxLength)
    {
        string clean = value?.Trim() ?? string.Empty;
        if (clean.Length == 0)
        {
            throw new ArgumentException($"{fieldName} is required.", fieldName);
        }

        if (clean.Length > maxLength)
        {
            throw new ArgumentException($"{fieldName} must be {maxLength} characters or fewer.", fieldName);
        }

        return clean;
    }

    public static string? OptionalText(string? value, string fieldName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string clean = value.Trim();
        if (clean.Length > maxLength)
        {
            throw new ArgumentException($"{fieldName} must be {maxLength} characters or fewer.", fieldName);
        }

        return clean;
    }

    public static string RequireChoice(string? value, string[] allowedValues, string fieldName)
    {
        string clean = value?.Trim() ?? string.Empty;
        if (!allowedValues.Contains(clean, StringComparer.Ordinal))
        {
            throw new ArgumentException(
                $"{fieldName} must be one of: {string.Join(", ", allowedValues)}.",
                fieldName);
        }

        return clean;
    }

    public static int RequireRange(int value, string fieldName, int minimum, int maximum)
    {
        if (value < minimum || value > maximum)
        {
            throw new ArgumentOutOfRangeException(
                fieldName,
                $"{fieldName} must be between {minimum} and {maximum}.");
        }

        return value;
    }

    public static decimal RequireNonNegative(decimal value, string fieldName)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(fieldName, $"{fieldName} cannot be negative.");
        }

        return value;
    }

    public static (int Offset, int PageSize) ValidatePage(int pageNumber, int pageSize)
    {
        if (pageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageNumber), "Page number must be at least 1.");
        }

        if (pageSize < 1 || pageSize > MaxPageSize)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageSize),
                $"Page size must be between 1 and {MaxPageSize}.");
        }

        long offset = (long)(pageNumber - 1) * pageSize;
        if (offset > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(pageNumber), "Page number is too large.");
        }

        return ((int)offset, pageSize);
    }
}
