using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.StudyYears and provides ADO.NET operations for the table.
/// </summary>
public class StudyYear
{
    public byte StudyYearId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Stage { get; set; } = string.Empty;

    public byte SequenceNo { get; set; }

    public byte? NextStudyYearId { get; set; }

    /// <summary>
    /// Returns all rows from dbo.StudyYears ordered by primary key.
    /// </summary>
    public static List<StudyYear> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT StudyYearId, Name, Stage, SequenceNo, NextStudyYearId
            FROM dbo.StudyYears
            ORDER BY StudyYearId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<StudyYear> items = new List<StudyYear>();
        while (reader.Read())
        {
            items.Add(MapStudyYear(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static StudyYear? GetById(DatabaseConnectionFactory connectionFactory, byte studyYearId)
    {
        const string sql = @"
            SELECT StudyYearId, Name, Stage, SequenceNo, NextStudyYearId
            FROM dbo.StudyYears
            WHERE StudyYearId = @StudyYearId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@StudyYearId", SqlDbType.TinyInt, studyYearId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapStudyYear(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.StudyYears.
    /// </summary>
    public static bool Insert(DatabaseConnectionFactory connectionFactory, StudyYear entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.StudyYears (StudyYearId, Name, Stage, SequenceNo, NextStudyYearId)
            VALUES (@StudyYearId, @Name, @Stage, @SequenceNo, @NextStudyYearId);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@StudyYearId", SqlDbType.TinyInt, entity.StudyYearId);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 50);
        AddParameter(command, "@Stage", SqlDbType.NVarChar, entity.Stage, size: 20);
        AddParameter(command, "@SequenceNo", SqlDbType.TinyInt, entity.SequenceNo);
        AddParameter(command, "@NextStudyYearId", SqlDbType.TinyInt, entity.NextStudyYearId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Updates an existing row by primary key.
    /// </summary>
    public static bool Update(DatabaseConnectionFactory connectionFactory, StudyYear entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.StudyYears
            SET Name = @Name,
            Stage = @Stage,
            SequenceNo = @SequenceNo,
            NextStudyYearId = @NextStudyYearId
            WHERE StudyYearId = @StudyYearId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 50);
        AddParameter(command, "@Stage", SqlDbType.NVarChar, entity.Stage, size: 20);
        AddParameter(command, "@SequenceNo", SqlDbType.TinyInt, entity.SequenceNo);
        AddParameter(command, "@NextStudyYearId", SqlDbType.TinyInt, entity.NextStudyYearId);
        AddParameter(command, "@StudyYearId", SqlDbType.TinyInt, entity.StudyYearId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, byte studyYearId)
    {
        const string sql = @"
            DELETE FROM dbo.StudyYears
            WHERE StudyYearId = @StudyYearId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@StudyYearId", SqlDbType.TinyInt, studyYearId);

        return command.ExecuteNonQuery() > 0;
    }

    private static StudyYear MapStudyYear(SqlDataReader reader)
    {
        return new StudyYear
        {
            StudyYearId = reader.GetByte(0),
            Name = reader.GetString(1),
            Stage = reader.GetString(2),
            SequenceNo = reader.GetByte(3),
            NextStudyYearId = reader.IsDBNull(4) ? null : reader.GetByte(4),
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
