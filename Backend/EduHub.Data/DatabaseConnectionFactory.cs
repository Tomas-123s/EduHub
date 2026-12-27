using Microsoft.Data.SqlClient;

namespace EduHub.Data;

/// <summary>
/// Creates SQL Server connections using the configured connection string.
/// Database access classes use this factory instead of building connection strings themselves.
/// </summary>
public class DatabaseConnectionFactory
{
    private readonly string _connectionString;

    public DatabaseConnectionFactory(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Connection string must not be empty.", nameof(connectionString));
        }

        _connectionString = connectionString;
    }

    /// <summary>
    /// Returns a new, closed SQL Server connection.
    /// The caller is responsible for opening and disposing the connection.
    /// </summary>
    public SqlConnection CreateConnection()
    {
        return new SqlConnection(_connectionString);
    }
}
