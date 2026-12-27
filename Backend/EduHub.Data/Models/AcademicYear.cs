using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.AcademicYears and provides ADO.NET operations for the table.
/// </summary>
public class AcademicYear
{
    public long AcademicYearId { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public short PreservationGracePeriodDays { get; set; } = 30;

    public decimal? PreservationPrice { get; set; }

    public bool IsPreservationActive { get; set; } = false;

    public bool IsActive { get; set; } = false;

    /// <summary>
    /// Returns all rows from dbo.AcademicYears ordered by primary key.
    /// </summary>
    public static List<AcademicYear> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT AcademicYearId, Name, StartDate, EndDate, PreservationGracePeriodDays, PreservationPrice, IsPreservationActive, IsActive
            FROM dbo.AcademicYears
            ORDER BY AcademicYearId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<AcademicYear> items = new List<AcademicYear>();
        while (reader.Read())
        {
            items.Add(MapAcademicYear(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static AcademicYear? GetById(DatabaseConnectionFactory connectionFactory, long academicYearId)
    {
        const string sql = @"
            SELECT AcademicYearId, Name, StartDate, EndDate, PreservationGracePeriodDays, PreservationPrice, IsPreservationActive, IsActive
            FROM dbo.AcademicYears
            WHERE AcademicYearId = @AcademicYearId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AcademicYearId", SqlDbType.BigInt, academicYearId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapAcademicYear(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.AcademicYears and returns the generated AcademicYearId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, AcademicYear entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.AcademicYears (Name, StartDate, EndDate, PreservationGracePeriodDays, PreservationPrice, IsPreservationActive, IsActive)
            OUTPUT INSERTED.AcademicYearId
            VALUES (@Name, @StartDate, @EndDate, @PreservationGracePeriodDays, @PreservationPrice, @IsPreservationActive, @IsActive);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 50);
        AddParameter(command, "@StartDate", SqlDbType.Date, entity.StartDate);
        AddParameter(command, "@EndDate", SqlDbType.Date, entity.EndDate);
        AddParameter(command, "@PreservationGracePeriodDays", SqlDbType.SmallInt, entity.PreservationGracePeriodDays);
        AddParameter(command, "@PreservationPrice", SqlDbType.Decimal, entity.PreservationPrice, precision: 12, scale: 2);
        AddParameter(command, "@IsPreservationActive", SqlDbType.Bit, entity.IsPreservationActive);
        AddParameter(command, "@IsActive", SqlDbType.Bit, entity.IsActive);

        object? result = command.ExecuteScalar();
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting the row did not return an identity value.");
        }

        return Convert.ToInt64(result);
    }

    /// <summary>
    /// Updates an existing row by primary key.
    /// </summary>
    public static bool Update(DatabaseConnectionFactory connectionFactory, AcademicYear entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.AcademicYears
            SET Name = @Name,
            StartDate = @StartDate,
            EndDate = @EndDate,
            PreservationGracePeriodDays = @PreservationGracePeriodDays,
            PreservationPrice = @PreservationPrice,
            IsPreservationActive = @IsPreservationActive,
            IsActive = @IsActive
            WHERE AcademicYearId = @AcademicYearId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 50);
        AddParameter(command, "@StartDate", SqlDbType.Date, entity.StartDate);
        AddParameter(command, "@EndDate", SqlDbType.Date, entity.EndDate);
        AddParameter(command, "@PreservationGracePeriodDays", SqlDbType.SmallInt, entity.PreservationGracePeriodDays);
        AddParameter(command, "@PreservationPrice", SqlDbType.Decimal, entity.PreservationPrice, precision: 12, scale: 2);
        AddParameter(command, "@IsPreservationActive", SqlDbType.Bit, entity.IsPreservationActive);
        AddParameter(command, "@IsActive", SqlDbType.Bit, entity.IsActive);
        AddParameter(command, "@AcademicYearId", SqlDbType.BigInt, entity.AcademicYearId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long academicYearId)
    {
        const string sql = @"
            DELETE FROM dbo.AcademicYears
            WHERE AcademicYearId = @AcademicYearId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AcademicYearId", SqlDbType.BigInt, academicYearId);

        return command.ExecuteNonQuery() > 0;
    }

    private static AcademicYear MapAcademicYear(SqlDataReader reader)
    {
        return new AcademicYear
        {
            AcademicYearId = reader.GetInt64(0),
            Name = reader.GetString(1),
            StartDate = reader.GetDateTime(2),
            EndDate = reader.GetDateTime(3),
            PreservationGracePeriodDays = reader.GetInt16(4),
            PreservationPrice = reader.IsDBNull(5) ? null : reader.GetDecimal(5),
            IsPreservationActive = reader.GetBoolean(6),
            IsActive = reader.GetBoolean(7),
        };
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
