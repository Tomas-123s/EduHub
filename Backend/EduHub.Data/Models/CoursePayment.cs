using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.CoursePayments and provides ADO.NET operations for the table.
/// </summary>
public class CoursePayment
{
    public long CoursePaymentId { get; set; }

    public long? CourseEnrollmentId { get; set; }

    public long CourseEnrollmentIdSnapshot { get; set; }

    public long CourseIdSnapshot { get; set; }

    public string CourseTitleSnapshot { get; set; } = string.Empty;

    public long TeacherSpaceIdSnapshot { get; set; }

    public long TeacherPersonIdSnapshot { get; set; }

    public string TeacherNameSnapshot { get; set; } = string.Empty;

    public string TeacherPhoneSnapshot { get; set; } = string.Empty;

    public long? StudentPersonId { get; set; }

    public long StudentPersonIdSnapshot { get; set; }

    public string StudentNameSnapshot { get; set; } = string.Empty;

    public string StudentPhoneSnapshot { get; set; } = string.Empty;

    public decimal OriginalPriceSnapshot { get; set; }

    public long? AppliedDiscountId { get; set; }

    public string? DiscountTypeSnapshot { get; set; }

    public decimal? DiscountValueSnapshot { get; set; }

    public decimal DiscountAmountSnapshot { get; set; }

    public decimal FinalAmountSnapshot { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;

    public string Status { get; set; } = "Pending";

    public DateTime CreatedAt { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    public long? ReviewedByPersonId { get; set; }

    public string? ReviewerNameSnapshot { get; set; }

    public string? ReviewNotes { get; set; }

    public string? PlatformFeeTypeSnapshot { get; set; }

    public decimal? PlatformFeeValueSnapshot { get; set; }

    public decimal? PlatformFeeAmountSnapshot { get; set; }

    public decimal? TeacherAmountSnapshot { get; set; }

    public string? PaymentProvider { get; set; }

    public string? ProviderTransactionId { get; set; }

    /// <summary>
    /// Returns all rows from dbo.CoursePayments ordered by primary key.
    /// </summary>
    public static async Task<List<CoursePayment>> GetAllAsync(
        DatabaseConnectionFactory connectionFactory,
        CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetAllCoreAsync(connection, null, cancellationToken);
    }

    /// <summary>
    /// Runs GetAll inside an existing database transaction.
    /// </summary>
    public static async Task<List<CoursePayment>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<CoursePayment>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CoursePaymentId, CourseEnrollmentId, CourseEnrollmentIdSnapshot, CourseIdSnapshot, CourseTitleSnapshot, TeacherSpaceIdSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, StudentPersonId, StudentPersonIdSnapshot, StudentNameSnapshot, StudentPhoneSnapshot, OriginalPriceSnapshot, AppliedDiscountId, DiscountTypeSnapshot, DiscountValueSnapshot, DiscountAmountSnapshot, FinalAmountSnapshot, PaymentMethod, Status, CreatedAt, ConfirmedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewNotes, PlatformFeeTypeSnapshot, PlatformFeeValueSnapshot, PlatformFeeAmountSnapshot, TeacherAmountSnapshot, PaymentProvider, ProviderTransactionId
            FROM dbo.CoursePayments
            ORDER BY CoursePaymentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<CoursePayment> items = new List<CoursePayment>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCoursePayment(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<CoursePayment?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long coursePaymentId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, coursePaymentId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<CoursePayment?> GetByIdAsync(
        DatabaseTransaction transaction,
        long coursePaymentId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, coursePaymentId, cancellationToken);
    }

    private static async Task<CoursePayment?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long coursePaymentId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CoursePaymentId, CourseEnrollmentId, CourseEnrollmentIdSnapshot, CourseIdSnapshot, CourseTitleSnapshot, TeacherSpaceIdSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, StudentPersonId, StudentPersonIdSnapshot, StudentNameSnapshot, StudentPhoneSnapshot, OriginalPriceSnapshot, AppliedDiscountId, DiscountTypeSnapshot, DiscountValueSnapshot, DiscountAmountSnapshot, FinalAmountSnapshot, PaymentMethod, Status, CreatedAt, ConfirmedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewNotes, PlatformFeeTypeSnapshot, PlatformFeeValueSnapshot, PlatformFeeAmountSnapshot, TeacherAmountSnapshot, PaymentProvider, ProviderTransactionId
            FROM dbo.CoursePayments
            WHERE CoursePaymentId = @CoursePaymentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CoursePaymentId", SqlDbType.BigInt, coursePaymentId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapCoursePayment(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.CoursePayments and returns the generated CoursePaymentId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        CoursePayment entity, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await InsertCoreAsync(connection, null, entity, cancellationToken);
    }

    /// <summary>
    /// Runs Insert inside an existing database transaction.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseTransaction transaction,
        CoursePayment entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CoursePayment entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.CoursePayments (CourseEnrollmentId, CourseEnrollmentIdSnapshot, CourseIdSnapshot, CourseTitleSnapshot, TeacherSpaceIdSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, StudentPersonId, StudentPersonIdSnapshot, StudentNameSnapshot, StudentPhoneSnapshot, OriginalPriceSnapshot, AppliedDiscountId, DiscountTypeSnapshot, DiscountValueSnapshot, DiscountAmountSnapshot, FinalAmountSnapshot, PaymentMethod, Status, ConfirmedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewNotes, PlatformFeeTypeSnapshot, PlatformFeeValueSnapshot, PlatformFeeAmountSnapshot, TeacherAmountSnapshot, PaymentProvider, ProviderTransactionId)
            OUTPUT INSERTED.CoursePaymentId
            VALUES (@CourseEnrollmentId, @CourseEnrollmentIdSnapshot, @CourseIdSnapshot, @CourseTitleSnapshot, @TeacherSpaceIdSnapshot, @TeacherPersonIdSnapshot, @TeacherPhoneSnapshot, @StudentPersonId, @StudentPersonIdSnapshot, @StudentNameSnapshot, @StudentPhoneSnapshot, @OriginalPriceSnapshot, @AppliedDiscountId, @DiscountTypeSnapshot, @DiscountValueSnapshot, @DiscountAmountSnapshot, @FinalAmountSnapshot, @PaymentMethod, @Status, @ConfirmedAt, @ReviewedByPersonId, @ReviewerNameSnapshot, @ReviewNotes, @PlatformFeeTypeSnapshot, @PlatformFeeValueSnapshot, @PlatformFeeAmountSnapshot, @TeacherAmountSnapshot, @PaymentProvider, @ProviderTransactionId);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseEnrollmentId", SqlDbType.BigInt, entity.CourseEnrollmentId);
        AddParameter(command, "@CourseEnrollmentIdSnapshot", SqlDbType.BigInt, entity.CourseEnrollmentIdSnapshot);
        AddParameter(command, "@CourseIdSnapshot", SqlDbType.BigInt, entity.CourseIdSnapshot);
        AddParameter(command, "@CourseTitleSnapshot", SqlDbType.NVarChar, entity.CourseTitleSnapshot, size: 200);
        AddParameter(command, "@TeacherSpaceIdSnapshot", SqlDbType.BigInt, entity.TeacherSpaceIdSnapshot);
        AddParameter(command, "@TeacherPersonIdSnapshot", SqlDbType.BigInt, entity.TeacherPersonIdSnapshot);
        AddParameter(command, "@TeacherNameSnapshot", SqlDbType.NVarChar, entity.TeacherNameSnapshot, size: 200);
        AddParameter(command, "@TeacherPhoneSnapshot", SqlDbType.NVarChar, entity.TeacherPhoneSnapshot, size: 32);
        AddParameter(command, "@StudentPersonId", SqlDbType.BigInt, entity.StudentPersonId);
        AddParameter(command, "@StudentPersonIdSnapshot", SqlDbType.BigInt, entity.StudentPersonIdSnapshot);
        AddParameter(command, "@StudentNameSnapshot", SqlDbType.NVarChar, entity.StudentNameSnapshot, size: 200);
        AddParameter(command, "@StudentPhoneSnapshot", SqlDbType.NVarChar, entity.StudentPhoneSnapshot, size: 32);
        AddParameter(command, "@OriginalPriceSnapshot", SqlDbType.Decimal, entity.OriginalPriceSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@AppliedDiscountId", SqlDbType.BigInt, entity.AppliedDiscountId);
        AddParameter(command, "@DiscountTypeSnapshot", SqlDbType.NVarChar, entity.DiscountTypeSnapshot, size: 20);
        AddParameter(command, "@DiscountValueSnapshot", SqlDbType.Decimal, entity.DiscountValueSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@DiscountAmountSnapshot", SqlDbType.Decimal, entity.DiscountAmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@FinalAmountSnapshot", SqlDbType.Decimal, entity.FinalAmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@PaymentMethod", SqlDbType.NVarChar, entity.PaymentMethod, size: 20);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@ConfirmedAt", SqlDbType.DateTime2, entity.ConfirmedAt);
        AddParameter(command, "@ReviewedByPersonId", SqlDbType.BigInt, entity.ReviewedByPersonId);
        AddParameter(command, "@ReviewerNameSnapshot", SqlDbType.NVarChar, entity.ReviewerNameSnapshot, size: 200);
        AddParameter(command, "@ReviewNotes", SqlDbType.NVarChar, entity.ReviewNotes, size: 1000);
        AddPaymentFeeParameters(command, entity);

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting the row did not return an identity value.");
        }

        return Convert.ToInt64(result);
    
    }

    /// <summary>
    /// Updates an existing row by primary key.
    /// </summary>
    public static async Task<bool> UpdateAsync(
        DatabaseConnectionFactory connectionFactory,
        CoursePayment entity, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await UpdateCoreAsync(connection, null, entity, cancellationToken);
    }

    /// <summary>
    /// Runs Update inside an existing database transaction.
    /// </summary>
    public static async Task<bool> UpdateAsync(
        DatabaseTransaction transaction,
        CoursePayment entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CoursePayment entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.CoursePayments
            SET CourseEnrollmentId = @CourseEnrollmentId,
            CourseEnrollmentIdSnapshot = @CourseEnrollmentIdSnapshot,
            CourseIdSnapshot = @CourseIdSnapshot,
            CourseTitleSnapshot = @CourseTitleSnapshot,
            TeacherSpaceIdSnapshot = @TeacherSpaceIdSnapshot,
            TeacherPersonIdSnapshot = @TeacherPersonIdSnapshot,
            TeacherNameSnapshot = @TeacherNameSnapshot,
            TeacherPhoneSnapshot = @TeacherPhoneSnapshot,
            StudentPersonId = @StudentPersonId,
            StudentPersonIdSnapshot = @StudentPersonIdSnapshot,
            StudentNameSnapshot = @StudentNameSnapshot,
            StudentPhoneSnapshot = @StudentPhoneSnapshot,
            OriginalPriceSnapshot = @OriginalPriceSnapshot,
            AppliedDiscountId = @AppliedDiscountId,
            DiscountTypeSnapshot = @DiscountTypeSnapshot,
            DiscountValueSnapshot = @DiscountValueSnapshot,
            DiscountAmountSnapshot = @DiscountAmountSnapshot,
            FinalAmountSnapshot = @FinalAmountSnapshot,
            PaymentMethod = @PaymentMethod,
            Status = @Status,
            ConfirmedAt = @ConfirmedAt,
            ReviewedByPersonId = @ReviewedByPersonId,
            ReviewerNameSnapshot = @ReviewerNameSnapshot,
            ReviewNotes = @ReviewNotes,
            PlatformFeeTypeSnapshot = @PlatformFeeTypeSnapshot,
            PlatformFeeValueSnapshot = @PlatformFeeValueSnapshot,
            PlatformFeeAmountSnapshot = @PlatformFeeAmountSnapshot,
            TeacherAmountSnapshot = @TeacherAmountSnapshot,
            PaymentProvider = @PaymentProvider,
            ProviderTransactionId = @ProviderTransactionId
            WHERE CoursePaymentId = @CoursePaymentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseEnrollmentId", SqlDbType.BigInt, entity.CourseEnrollmentId);
        AddParameter(command, "@CourseEnrollmentIdSnapshot", SqlDbType.BigInt, entity.CourseEnrollmentIdSnapshot);
        AddParameter(command, "@CourseIdSnapshot", SqlDbType.BigInt, entity.CourseIdSnapshot);
        AddParameter(command, "@CourseTitleSnapshot", SqlDbType.NVarChar, entity.CourseTitleSnapshot, size: 200);
        AddParameter(command, "@TeacherSpaceIdSnapshot", SqlDbType.BigInt, entity.TeacherSpaceIdSnapshot);
        AddParameter(command, "@TeacherPersonIdSnapshot", SqlDbType.BigInt, entity.TeacherPersonIdSnapshot);
        AddParameter(command, "@TeacherNameSnapshot", SqlDbType.NVarChar, entity.TeacherNameSnapshot, size: 200);
        AddParameter(command, "@TeacherPhoneSnapshot", SqlDbType.NVarChar, entity.TeacherPhoneSnapshot, size: 32);
        AddParameter(command, "@StudentPersonId", SqlDbType.BigInt, entity.StudentPersonId);
        AddParameter(command, "@StudentPersonIdSnapshot", SqlDbType.BigInt, entity.StudentPersonIdSnapshot);
        AddParameter(command, "@StudentNameSnapshot", SqlDbType.NVarChar, entity.StudentNameSnapshot, size: 200);
        AddParameter(command, "@StudentPhoneSnapshot", SqlDbType.NVarChar, entity.StudentPhoneSnapshot, size: 32);
        AddParameter(command, "@OriginalPriceSnapshot", SqlDbType.Decimal, entity.OriginalPriceSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@AppliedDiscountId", SqlDbType.BigInt, entity.AppliedDiscountId);
        AddParameter(command, "@DiscountTypeSnapshot", SqlDbType.NVarChar, entity.DiscountTypeSnapshot, size: 20);
        AddParameter(command, "@DiscountValueSnapshot", SqlDbType.Decimal, entity.DiscountValueSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@DiscountAmountSnapshot", SqlDbType.Decimal, entity.DiscountAmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@FinalAmountSnapshot", SqlDbType.Decimal, entity.FinalAmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@PaymentMethod", SqlDbType.NVarChar, entity.PaymentMethod, size: 20);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@ConfirmedAt", SqlDbType.DateTime2, entity.ConfirmedAt);
        AddParameter(command, "@ReviewedByPersonId", SqlDbType.BigInt, entity.ReviewedByPersonId);
        AddParameter(command, "@ReviewerNameSnapshot", SqlDbType.NVarChar, entity.ReviewerNameSnapshot, size: 200);
        AddParameter(command, "@ReviewNotes", SqlDbType.NVarChar, entity.ReviewNotes, size: 1000);
        AddPaymentFeeParameters(command, entity);
        AddParameter(command, "@CoursePaymentId", SqlDbType.BigInt, entity.CoursePaymentId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long coursePaymentId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, coursePaymentId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long coursePaymentId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, coursePaymentId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long coursePaymentId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.CoursePayments
            WHERE CoursePaymentId = @CoursePaymentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CoursePaymentId", SqlDbType.BigInt, coursePaymentId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByCourseEnrollmentId query.
    /// </summary>
    public static async Task<List<CoursePayment>> GetByCourseEnrollmentIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CoursePaymentId, CourseEnrollmentId, CourseEnrollmentIdSnapshot, CourseIdSnapshot, CourseTitleSnapshot, TeacherSpaceIdSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, StudentPersonId, StudentPersonIdSnapshot, StudentNameSnapshot, StudentPhoneSnapshot, OriginalPriceSnapshot, AppliedDiscountId, DiscountTypeSnapshot, DiscountValueSnapshot, DiscountAmountSnapshot, FinalAmountSnapshot, PaymentMethod, Status, CreatedAt, ConfirmedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewNotes, PlatformFeeTypeSnapshot, PlatformFeeValueSnapshot, PlatformFeeAmountSnapshot, TeacherAmountSnapshot, PaymentProvider, ProviderTransactionId
            FROM dbo.CoursePayments
            WHERE CourseEnrollmentId = @CourseEnrollmentId
            ORDER BY CoursePaymentId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseEnrollmentId", SqlDbType.BigInt, courseEnrollmentId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<CoursePayment> items = new List<CoursePayment>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCoursePayment(reader));
        }

        return items;
    }

    private static CoursePayment MapCoursePayment(SqlDataReader reader)
    {
        return new CoursePayment
        {
            CoursePaymentId = reader.GetInt64(0),
            CourseEnrollmentId = reader.IsDBNull(1) ? null : reader.GetInt64(1),
            CourseEnrollmentIdSnapshot = reader.GetInt64(2),
            CourseIdSnapshot = reader.GetInt64(3),
            CourseTitleSnapshot = reader.GetString(4),
            TeacherSpaceIdSnapshot = reader.GetInt64(5),
            TeacherPersonIdSnapshot = reader.GetInt64(6),
            TeacherNameSnapshot = reader.GetString(7),
            TeacherPhoneSnapshot = reader.GetString(8),
            StudentPersonId = reader.IsDBNull(9) ? null : reader.GetInt64(9),
            StudentPersonIdSnapshot = reader.GetInt64(10),
            StudentNameSnapshot = reader.GetString(11),
            StudentPhoneSnapshot = reader.GetString(12),
            OriginalPriceSnapshot = reader.GetDecimal(13),
            AppliedDiscountId = reader.IsDBNull(14) ? null : reader.GetInt64(14),
            DiscountTypeSnapshot = reader.IsDBNull(15) ? null : reader.GetString(15),
            DiscountValueSnapshot = reader.IsDBNull(16) ? null : reader.GetDecimal(16),
            DiscountAmountSnapshot = reader.GetDecimal(17),
            FinalAmountSnapshot = reader.GetDecimal(18),
            PaymentMethod = reader.GetString(19),
            Status = reader.GetString(20),
            CreatedAt = reader.GetDateTime(21),
            ConfirmedAt = reader.IsDBNull(22) ? null : reader.GetDateTime(22),
            ReviewedByPersonId = reader.IsDBNull(23) ? null : reader.GetInt64(23),
            ReviewerNameSnapshot = reader.IsDBNull(24) ? null : reader.GetString(24),
            ReviewNotes = reader.IsDBNull(25) ? null : reader.GetString(25),
            PlatformFeeTypeSnapshot = reader.IsDBNull(26) ? null : reader.GetString(26),
            PlatformFeeValueSnapshot = reader.IsDBNull(27) ? null : reader.GetDecimal(27),
            PlatformFeeAmountSnapshot = reader.IsDBNull(28) ? null : reader.GetDecimal(28),
            TeacherAmountSnapshot = reader.IsDBNull(29) ? null : reader.GetDecimal(29),
            PaymentProvider = reader.IsDBNull(30) ? null : reader.GetString(30),
            ProviderTransactionId = reader.IsDBNull(31) ? null : reader.GetString(31),
        };
    }

    private static void AddPaymentFeeParameters(SqlCommand command, CoursePayment entity)
    {
        AddParameter(command, "@PlatformFeeTypeSnapshot", SqlDbType.NVarChar, entity.PlatformFeeTypeSnapshot, size: 20);
        AddParameter(command, "@PlatformFeeValueSnapshot", SqlDbType.Decimal, entity.PlatformFeeValueSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@PlatformFeeAmountSnapshot", SqlDbType.Decimal, entity.PlatformFeeAmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@TeacherAmountSnapshot", SqlDbType.Decimal, entity.TeacherAmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@PaymentProvider", SqlDbType.NVarChar, entity.PaymentProvider, size: 40);
        AddParameter(command, "@ProviderTransactionId", SqlDbType.NVarChar, entity.ProviderTransactionId, size: 150);
    }

    private static void AddParameter(
        SqlCommand command,
        string name,
        SqlDbType type,
        object? value,
        int size = 0,
        byte precision = 0,
        byte scale = 0)
    {
        SqlParameter parameter = command.Parameters.Add(name, type);
        if (size != 0)
        {
            parameter.Size = size;
        }

        if (precision > 0)
        {
            parameter.Precision = precision;
            parameter.Scale = scale;
        }

        parameter.Value = value ?? DBNull.Value;
    }
}
