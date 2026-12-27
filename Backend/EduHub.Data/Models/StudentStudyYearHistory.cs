using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.StudentStudyYearHistory and provides ADO.NET operations for the table.
/// </summary>
public class StudentStudyYearHistory
{
    public long StudentStudyYearHistoryId { get; set; }

    public long StudentPersonId { get; set; }

    public long AcademicYearId { get; set; }

    public byte? FromStudyYearId { get; set; }

    public byte? ToStudyYearId { get; set; }

    public long QualifyingPreservationRecordId { get; set; }

    public DateTime ChangedAt { get; set; }

    public string ChangeReason { get; set; } = string.Empty;

    /// <summary>
    /// Returns all rows from dbo.StudentStudyYearHistory ordered by primary key.
    /// </summary>
    public static List<StudentStudyYearHistory> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT StudentStudyYearHistoryId, StudentPersonId, AcademicYearId, FromStudyYearId, ToStudyYearId, QualifyingPreservationRecordId, ChangedAt, ChangeReason
            FROM dbo.StudentStudyYearHistory
            ORDER BY StudentStudyYearHistoryId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<StudentStudyYearHistory> items = new List<StudentStudyYearHistory>();
        while (reader.Read())
        {
            items.Add(MapStudentStudyYearHistory(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static StudentStudyYearHistory? GetById(DatabaseConnectionFactory connectionFactory, long studentStudyYearHistoryId)
    {
        const string sql = @"
            SELECT StudentStudyYearHistoryId, StudentPersonId, AcademicYearId, FromStudyYearId, ToStudyYearId, QualifyingPreservationRecordId, ChangedAt, ChangeReason
            FROM dbo.StudentStudyYearHistory
            WHERE StudentStudyYearHistoryId = @StudentStudyYearHistoryId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@StudentStudyYearHistoryId", SqlDbType.BigInt, studentStudyYearHistoryId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapStudentStudyYearHistory(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.StudentStudyYearHistory and returns the generated StudentStudyYearHistoryId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, StudentStudyYearHistory entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.StudentStudyYearHistory (StudentPersonId, AcademicYearId, FromStudyYearId, ToStudyYearId, QualifyingPreservationRecordId, ChangeReason)
            OUTPUT INSERTED.StudentStudyYearHistoryId
            VALUES (@StudentPersonId, @AcademicYearId, @FromStudyYearId, @ToStudyYearId, @QualifyingPreservationRecordId, @ChangeReason);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@StudentPersonId", SqlDbType.BigInt, entity.StudentPersonId);
        AddParameter(command, "@AcademicYearId", SqlDbType.BigInt, entity.AcademicYearId);
        AddParameter(command, "@FromStudyYearId", SqlDbType.TinyInt, entity.FromStudyYearId);
        AddParameter(command, "@ToStudyYearId", SqlDbType.TinyInt, entity.ToStudyYearId);
        AddParameter(command, "@QualifyingPreservationRecordId", SqlDbType.BigInt, entity.QualifyingPreservationRecordId);
        AddParameter(command, "@ChangeReason", SqlDbType.NVarChar, entity.ChangeReason, size: 200);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, StudentStudyYearHistory entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.StudentStudyYearHistory
            SET StudentPersonId = @StudentPersonId,
            AcademicYearId = @AcademicYearId,
            FromStudyYearId = @FromStudyYearId,
            ToStudyYearId = @ToStudyYearId,
            QualifyingPreservationRecordId = @QualifyingPreservationRecordId,
            ChangedAt = @ChangedAt,
            ChangeReason = @ChangeReason
            WHERE StudentStudyYearHistoryId = @StudentStudyYearHistoryId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@StudentPersonId", SqlDbType.BigInt, entity.StudentPersonId);
        AddParameter(command, "@AcademicYearId", SqlDbType.BigInt, entity.AcademicYearId);
        AddParameter(command, "@FromStudyYearId", SqlDbType.TinyInt, entity.FromStudyYearId);
        AddParameter(command, "@ToStudyYearId", SqlDbType.TinyInt, entity.ToStudyYearId);
        AddParameter(command, "@QualifyingPreservationRecordId", SqlDbType.BigInt, entity.QualifyingPreservationRecordId);
        AddParameter(command, "@ChangedAt", SqlDbType.DateTime2, entity.ChangedAt);
        AddParameter(command, "@ChangeReason", SqlDbType.NVarChar, entity.ChangeReason, size: 200);
        AddParameter(command, "@StudentStudyYearHistoryId", SqlDbType.BigInt, entity.StudentStudyYearHistoryId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long studentStudyYearHistoryId)
    {
        const string sql = @"
            DELETE FROM dbo.StudentStudyYearHistory
            WHERE StudentStudyYearHistoryId = @StudentStudyYearHistoryId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@StudentStudyYearHistoryId", SqlDbType.BigInt, studentStudyYearHistoryId);

        return command.ExecuteNonQuery() > 0;
    }

    private static StudentStudyYearHistory MapStudentStudyYearHistory(SqlDataReader reader)
    {
        return new StudentStudyYearHistory
        {
            StudentStudyYearHistoryId = reader.GetInt64(0),
            StudentPersonId = reader.GetInt64(1),
            AcademicYearId = reader.GetInt64(2),
            FromStudyYearId = reader.IsDBNull(3) ? null : reader.GetByte(3),
            ToStudyYearId = reader.IsDBNull(4) ? null : reader.GetByte(4),
            QualifyingPreservationRecordId = reader.GetInt64(5),
            ChangedAt = reader.GetDateTime(6),
            ChangeReason = reader.GetString(7),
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
