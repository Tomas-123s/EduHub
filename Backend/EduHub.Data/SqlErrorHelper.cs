using Microsoft.Data.SqlClient;

namespace EduHub.Data;

/// <summary>
/// Recognizes SQL Server constraint errors so the Business layer can return clear messages.
/// </summary>
public static class SqlErrorHelper
{
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    /// <summary>
    /// Returns true when the exception (or an inner exception) is a SQL Server unique-key violation.
    /// </summary>
    public static bool IsUniqueViolation(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException sqlException &&
                (sqlException.Number == UniqueIndexViolation || sqlException.Number == UniqueConstraintViolation))
            {
                return true;
            }
        }

        return false;
    }
}
