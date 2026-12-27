using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.UserAccounts and provides ADO.NET operations for the UserAccounts table.
/// </summary>
public class UserAccount
{
    public long UserAccountId { get; set; }

    public long PersonId { get; set; }

    public string LoginPhone { get; set; } = string.Empty;

    public string? NormalizedEmail { get; set; }

    public string PasswordHash { get; set; } = string.Empty;

    public string AccountType { get; set; } = string.Empty;

    public string AccountStatus { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime? LastLoginAt { get; set; }

    /// <summary>
    /// Inserts a new row into dbo.UserAccounts and returns the generated UserAccountId.
    /// AccountStatus is left to the database default (Active).
    /// </summary>
    public static long Insert(
        DatabaseConnectionFactory connectionFactory,
        long personId,
        string loginPhone,
        string? normalizedEmail,
        string passwordHash,
        string accountType)
    {
        if (string.IsNullOrWhiteSpace(loginPhone))
        {
            throw new ArgumentException("Login phone is required.", nameof(loginPhone));
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("Password hash is required.", nameof(passwordHash));
        }

        if (string.IsNullOrWhiteSpace(accountType))
        {
            throw new ArgumentException("Account type is required.", nameof(accountType));
        }

        const string sql = @"
            INSERT INTO dbo.UserAccounts (PersonId, LoginPhone, NormalizedEmail, PasswordHash, AccountType)
            OUTPUT INSERTED.UserAccountId
            VALUES (@PersonId, @LoginPhone, @NormalizedEmail, @PasswordHash, @AccountType);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@PersonId", SqlDbType.BigInt).Value = personId;
        command.Parameters.Add("@LoginPhone", SqlDbType.NVarChar, 32).Value = loginPhone;
        command.Parameters.Add("@NormalizedEmail", SqlDbType.NVarChar, 320).Value = (object?)normalizedEmail ?? DBNull.Value;
        command.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 500).Value = passwordHash;
        command.Parameters.Add("@AccountType", SqlDbType.NVarChar, 20).Value = accountType;

        object? result = command.ExecuteScalar();
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting the user account did not return a UserAccountId.");
        }

        return Convert.ToInt64(result);
    }

    /// <summary>
    /// Returns one account by UserAccountId, or null when no row exists.
    /// </summary>
    public static UserAccount? GetById(DatabaseConnectionFactory connectionFactory, long userAccountId)
    {
        const string sql = @"
            SELECT UserAccountId, PersonId, LoginPhone, NormalizedEmail, PasswordHash,
                   AccountType, AccountStatus, CreatedAt, UpdatedAt, LastLoginAt
            FROM dbo.UserAccounts
            WHERE UserAccountId = @UserAccountId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserAccountId", SqlDbType.BigInt).Value = userAccountId;

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapUserAccount(reader);
    }

    /// <summary>
    /// Returns one account by normalized email, or null when no row exists.
    /// </summary>
    public static UserAccount? GetByNormalizedEmail(
        DatabaseConnectionFactory connectionFactory,
        string normalizedEmail)
    {
        if (string.IsNullOrWhiteSpace(normalizedEmail))
        {
            throw new ArgumentException("Normalized email is required.", nameof(normalizedEmail));
        }

        const string sql = @"
            SELECT UserAccountId, PersonId, LoginPhone, NormalizedEmail, PasswordHash,
                   AccountType, AccountStatus, CreatedAt, UpdatedAt, LastLoginAt
            FROM dbo.UserAccounts
            WHERE NormalizedEmail = @NormalizedEmail;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@NormalizedEmail", SqlDbType.NVarChar, 320).Value = normalizedEmail;

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapUserAccount(reader);
    }

    /// <summary>
    /// Returns one account by login phone, or null when no row exists.
    /// </summary>
    public static UserAccount? GetByLoginPhone(DatabaseConnectionFactory connectionFactory, string loginPhone)
    {
        if (string.IsNullOrWhiteSpace(loginPhone))
        {
            throw new ArgumentException("Login phone is required.", nameof(loginPhone));
        }

        const string sql = @"
            SELECT UserAccountId, PersonId, LoginPhone, NormalizedEmail, PasswordHash,
                   AccountType, AccountStatus, CreatedAt, UpdatedAt, LastLoginAt
            FROM dbo.UserAccounts
            WHERE LoginPhone = @LoginPhone;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@LoginPhone", SqlDbType.NVarChar, 32).Value = loginPhone;

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapUserAccount(reader);
    }

    /// <summary>
    /// Returns the account belonging to a person, or null when no row exists.
    /// </summary>
    public static UserAccount? GetByPersonId(DatabaseConnectionFactory connectionFactory, long personId)
    {
        const string sql = @"
            SELECT UserAccountId, PersonId, LoginPhone, NormalizedEmail, PasswordHash,
                   AccountType, AccountStatus, CreatedAt, UpdatedAt, LastLoginAt
            FROM dbo.UserAccounts
            WHERE PersonId = @PersonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@PersonId", SqlDbType.BigInt).Value = personId;

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapUserAccount(reader);
    }

    /// <summary>
    /// Sets LastLoginAt and UpdatedAt to the current UTC time.
    /// Returns true when a row was updated, or false when the UserAccountId was not found.
    /// </summary>
    public static bool UpdateLastLogin(DatabaseConnectionFactory connectionFactory, long userAccountId)
    {
        const string sql = @"
            UPDATE dbo.UserAccounts
            SET LastLoginAt = SYSUTCDATETIME(),
                UpdatedAt = SYSUTCDATETIME()
            WHERE UserAccountId = @UserAccountId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserAccountId", SqlDbType.BigInt).Value = userAccountId;

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Updates the account status. Returns true when a row was updated.
    /// </summary>
    public static bool UpdateStatus(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        string accountStatus)
    {
        if (string.IsNullOrWhiteSpace(accountStatus))
        {
            throw new ArgumentException("Account status is required.", nameof(accountStatus));
        }

        const string sql = @"
            UPDATE dbo.UserAccounts
            SET AccountStatus = @AccountStatus,
                UpdatedAt = SYSUTCDATETIME()
            WHERE UserAccountId = @UserAccountId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@AccountStatus", SqlDbType.NVarChar, 20).Value = accountStatus;
        command.Parameters.Add("@UserAccountId", SqlDbType.BigInt).Value = userAccountId;

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Updates the stored password hash. Returns true when a row was updated.
    /// </summary>
    public static bool UpdatePasswordHash(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("Password hash is required.", nameof(passwordHash));
        }

        const string sql = @"
            UPDATE dbo.UserAccounts
            SET PasswordHash = @PasswordHash,
                UpdatedAt = SYSUTCDATETIME()
            WHERE UserAccountId = @UserAccountId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 500).Value = passwordHash;
        command.Parameters.Add("@UserAccountId", SqlDbType.BigInt).Value = userAccountId;

        return command.ExecuteNonQuery() > 0;
    }

    private static UserAccount MapUserAccount(SqlDataReader reader)
    {
        return new UserAccount
        {
            UserAccountId = reader.GetInt64(0),
            PersonId = reader.GetInt64(1),
            LoginPhone = reader.GetString(2),
            NormalizedEmail = reader.IsDBNull(3) ? null : reader.GetString(3),
            PasswordHash = reader.GetString(4),
            AccountType = reader.GetString(5),
            AccountStatus = reader.GetString(6),
            CreatedAt = reader.GetDateTime(7),
            UpdatedAt = reader.GetDateTime(8),
            LastLoginAt = reader.IsDBNull(9) ? null : reader.GetDateTime(9)
        };
    }
}
