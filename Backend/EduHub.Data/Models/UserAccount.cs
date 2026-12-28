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
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        long personId, string loginPhone, string? normalizedEmail, string passwordHash, string accountType, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await InsertCoreAsync(connection, null, personId, loginPhone, normalizedEmail, passwordHash, accountType, cancellationToken);
    }

    /// <summary>
    /// Runs Insert inside an existing database transaction.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseTransaction transaction,
        long personId, string loginPhone, string? normalizedEmail, string passwordHash, string accountType, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, personId, loginPhone, normalizedEmail, passwordHash, accountType, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long personId, string loginPhone, string? normalizedEmail, string passwordHash, string accountType, CancellationToken cancellationToken = default)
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


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@PersonId", SqlDbType.BigInt).Value = personId;
        command.Parameters.Add("@LoginPhone", SqlDbType.NVarChar, 32).Value = loginPhone;
        command.Parameters.Add("@NormalizedEmail", SqlDbType.NVarChar, 320).Value = (object?)normalizedEmail ?? DBNull.Value;
        command.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 500).Value = passwordHash;
        command.Parameters.Add("@AccountType", SqlDbType.NVarChar, 20).Value = accountType;

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting the user account did not return a UserAccountId.");
        }

        return Convert.ToInt64(result);
    
    }

    /// <summary>
    /// Returns one account by UserAccountId, or null when no row exists.
    /// </summary>
    public static async Task<UserAccount?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, userAccountId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<UserAccount?> GetByIdAsync(
        DatabaseTransaction transaction,
        long userAccountId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, userAccountId, cancellationToken);
    }

    private static async Task<UserAccount?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long userAccountId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT UserAccountId, PersonId, LoginPhone, NormalizedEmail, PasswordHash,
                   AccountType, AccountStatus, CreatedAt, UpdatedAt, LastLoginAt
            FROM dbo.UserAccounts
            WHERE UserAccountId = @UserAccountId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@UserAccountId", SqlDbType.BigInt).Value = userAccountId;

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapUserAccount(reader);
    
    }

    /// <summary>
    /// Returns one account by normalized email, or null when no row exists.
    /// </summary>
    public static async Task<UserAccount?> GetByNormalizedEmailAsync(
        DatabaseConnectionFactory connectionFactory,
        string normalizedEmail, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByNormalizedEmailCoreAsync(connection, null, normalizedEmail, cancellationToken);
    }

    /// <summary>
    /// Runs GetByNormalizedEmail inside an existing database transaction.
    /// </summary>
    public static async Task<UserAccount?> GetByNormalizedEmailAsync(
        DatabaseTransaction transaction,
        string normalizedEmail, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByNormalizedEmailCoreAsync(transaction.Connection, transaction.Transaction, normalizedEmail, cancellationToken);
    }

    private static async Task<UserAccount?> GetByNormalizedEmailCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        string normalizedEmail, CancellationToken cancellationToken = default)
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


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@NormalizedEmail", SqlDbType.NVarChar, 320).Value = normalizedEmail;

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapUserAccount(reader);
    
    }

    /// <summary>
    /// Returns one account by login phone, or null when no row exists.
    /// </summary>
    public static async Task<UserAccount?> GetByLoginPhoneAsync(
        DatabaseConnectionFactory connectionFactory,
        string loginPhone, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByLoginPhoneCoreAsync(connection, null, loginPhone, cancellationToken);
    }

    /// <summary>
    /// Runs GetByLoginPhone inside an existing database transaction.
    /// </summary>
    public static async Task<UserAccount?> GetByLoginPhoneAsync(
        DatabaseTransaction transaction,
        string loginPhone, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByLoginPhoneCoreAsync(transaction.Connection, transaction.Transaction, loginPhone, cancellationToken);
    }

    private static async Task<UserAccount?> GetByLoginPhoneCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        string loginPhone, CancellationToken cancellationToken = default)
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


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@LoginPhone", SqlDbType.NVarChar, 32).Value = loginPhone;

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapUserAccount(reader);
    
    }

    /// <summary>
    /// Returns the account belonging to a person, or null when no row exists.
    /// </summary>
    public static async Task<UserAccount?> GetByPersonIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long personId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByPersonIdCoreAsync(connection, null, personId, cancellationToken);
    }

    /// <summary>
    /// Runs GetByPersonId inside an existing database transaction.
    /// </summary>
    public static async Task<UserAccount?> GetByPersonIdAsync(
        DatabaseTransaction transaction,
        long personId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByPersonIdCoreAsync(transaction.Connection, transaction.Transaction, personId, cancellationToken);
    }

    private static async Task<UserAccount?> GetByPersonIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long personId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT UserAccountId, PersonId, LoginPhone, NormalizedEmail, PasswordHash,
                   AccountType, AccountStatus, CreatedAt, UpdatedAt, LastLoginAt
            FROM dbo.UserAccounts
            WHERE PersonId = @PersonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@PersonId", SqlDbType.BigInt).Value = personId;

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapUserAccount(reader);
    
    }

    /// <summary>
    /// Sets LastLoginAt and UpdatedAt to the current UTC time.
    /// Returns true when a row was updated, or false when the UserAccountId was not found.
    /// </summary>
    public static async Task<bool> UpdateLastLoginAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await UpdateLastLoginCoreAsync(connection, null, userAccountId, cancellationToken);
    }

    /// <summary>
    /// Runs UpdateLastLogin inside an existing database transaction.
    /// </summary>
    public static async Task<bool> UpdateLastLoginAsync(
        DatabaseTransaction transaction,
        long userAccountId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateLastLoginCoreAsync(transaction.Connection, transaction.Transaction, userAccountId, cancellationToken);
    }

    private static async Task<bool> UpdateLastLoginCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long userAccountId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE dbo.UserAccounts
            SET LastLoginAt = SYSUTCDATETIME(),
                UpdatedAt = SYSUTCDATETIME()
            WHERE UserAccountId = @UserAccountId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@UserAccountId", SqlDbType.BigInt).Value = userAccountId;

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Updates the account status. Returns true when a row was updated.
    /// </summary>
    public static async Task<bool> UpdateStatusAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId, string accountStatus, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await UpdateStatusCoreAsync(connection, null, userAccountId, accountStatus, cancellationToken);
    }

    /// <summary>
    /// Runs UpdateStatus inside an existing database transaction.
    /// </summary>
    public static async Task<bool> UpdateStatusAsync(
        DatabaseTransaction transaction,
        long userAccountId, string accountStatus, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateStatusCoreAsync(transaction.Connection, transaction.Transaction, userAccountId, accountStatus, cancellationToken);
    }

    private static async Task<bool> UpdateStatusCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long userAccountId, string accountStatus, CancellationToken cancellationToken = default)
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


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@AccountStatus", SqlDbType.NVarChar, 20).Value = accountStatus;
        command.Parameters.Add("@UserAccountId", SqlDbType.BigInt).Value = userAccountId;

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Updates the stored password hash. Returns true when a row was updated.
    /// </summary>
    public static async Task<bool> UpdatePasswordHashAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId, string passwordHash, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await UpdatePasswordHashCoreAsync(connection, null, userAccountId, passwordHash, cancellationToken);
    }

    /// <summary>
    /// Runs UpdatePasswordHash inside an existing database transaction.
    /// </summary>
    public static async Task<bool> UpdatePasswordHashAsync(
        DatabaseTransaction transaction,
        long userAccountId, string passwordHash, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdatePasswordHashCoreAsync(transaction.Connection, transaction.Transaction, userAccountId, passwordHash, cancellationToken);
    }

    private static async Task<bool> UpdatePasswordHashCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long userAccountId, string passwordHash, CancellationToken cancellationToken = default)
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


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 500).Value = passwordHash;
        command.Parameters.Add("@UserAccountId", SqlDbType.BigInt).Value = userAccountId;

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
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
