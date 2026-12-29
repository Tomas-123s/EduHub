using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Stores the immutable platform fee created by one successfully uploaded video.
/// </summary>
public class VideoUsageFee
{
    public long VideoUsageFeeId { get; set; }

    public long? VideoId { get; set; }

    public long VideoIdSnapshot { get; set; }

    public string VideoTitleSnapshot { get; set; } = string.Empty;

    public long? TeacherSpaceId { get; set; }

    public long TeacherSpaceIdSnapshot { get; set; }

    public long TeacherPersonIdSnapshot { get; set; }

    public string TeacherNameSnapshot { get; set; } = string.Empty;

    public decimal FeeAmountSnapshot { get; set; }

    public string Status { get; set; } = "Unbilled";

    public long? TeacherUsageStatementId { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Creates one fee row for a video in the caller's transaction. Repeated Ready
    /// notifications return the original row instead of charging the same video twice.
    /// </summary>
    public static async Task<long> CreateForVideoAsync(
        DatabaseTransaction transaction,
        long videoId,
        decimal feeAmount,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string snapshotSql = @"
            SELECT v.VideoId, v.Title, ts.TeacherSpaceId, ts.Name,
                   teacher.PersonId, teacher.FullName
            FROM dbo.Videos v
            INNER JOIN dbo.Lessons l ON l.LessonId = v.LessonId
            INNER JOIN dbo.CourseSections cs ON cs.CourseSectionId = l.CourseSectionId
            INNER JOIN dbo.Courses c ON c.CourseId = cs.CourseId
            INNER JOIN dbo.TeacherSpaces ts ON ts.TeacherSpaceId = c.TeacherSpaceId
            INNER JOIN dbo.People teacher ON teacher.PersonId = ts.OwnerPersonId
            WHERE v.VideoId = @VideoId;";

        await using SqlCommand snapshotCommand = new SqlCommand(snapshotSql, transaction.Connection, transaction.Transaction);
        AddParameter(snapshotCommand, "@VideoId", SqlDbType.BigInt, videoId);
        await using SqlDataReader reader = await snapshotCommand.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException("The video or its TeacherSpace could not be found.");
        }

        long videoIdSnapshot = reader.GetInt64(0);
        string titleSnapshot = reader.GetString(1);
        long teacherSpaceId = reader.GetInt64(2);
        string teacherSpaceName = reader.GetString(3);
        long teacherPersonId = reader.GetInt64(4);
        string teacherName = reader.GetString(5);
        await reader.CloseAsync();

        const string existingSql = @"
            SELECT VideoUsageFeeId
            FROM dbo.VideoUsageFees
            WHERE VideoIdSnapshot = @VideoIdSnapshot;";

        await using SqlCommand existingCommand = new SqlCommand(existingSql, transaction.Connection, transaction.Transaction);
        AddParameter(existingCommand, "@VideoIdSnapshot", SqlDbType.BigInt, videoIdSnapshot);
        object? existingId = await existingCommand.ExecuteScalarAsync(cancellationToken);
        if (existingId is not null && existingId != DBNull.Value)
        {
            return Convert.ToInt64(existingId);
        }

        const string insertSql = @"
            INSERT INTO dbo.VideoUsageFees
                (VideoId, VideoIdSnapshot, VideoTitleSnapshot, TeacherSpaceId,
                 TeacherSpaceIdSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot,
                 FeeAmountSnapshot, Status)
            OUTPUT INSERTED.VideoUsageFeeId
            VALUES
                (@VideoId, @VideoIdSnapshot, @VideoTitleSnapshot, @TeacherSpaceId,
                 @TeacherSpaceIdSnapshot, @TeacherPersonIdSnapshot, @TeacherNameSnapshot,
                 @FeeAmountSnapshot, N'Unbilled');";

        await using SqlCommand insertCommand = new SqlCommand(insertSql, transaction.Connection, transaction.Transaction);
        AddParameter(insertCommand, "@VideoId", SqlDbType.BigInt, videoId);
        AddParameter(insertCommand, "@VideoIdSnapshot", SqlDbType.BigInt, videoIdSnapshot);
        AddParameter(insertCommand, "@VideoTitleSnapshot", SqlDbType.NVarChar, titleSnapshot, size: 200);
        AddParameter(insertCommand, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(insertCommand, "@TeacherSpaceIdSnapshot", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(insertCommand, "@TeacherPersonIdSnapshot", SqlDbType.BigInt, teacherPersonId);
        AddParameter(insertCommand, "@TeacherNameSnapshot", SqlDbType.NVarChar, teacherName, size: 200);
        AddParameter(insertCommand, "@FeeAmountSnapshot", SqlDbType.Decimal, feeAmount, precision: 12, scale: 2);

        object? result = await insertCommand.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt64(result);
    }

    public static async Task<List<VideoUsageFee>> GetByStatementIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long statementId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        const string sql = @"
            SELECT VideoUsageFeeId, VideoId, VideoIdSnapshot, VideoTitleSnapshot,
                   TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherPersonIdSnapshot,
                   TeacherNameSnapshot, FeeAmountSnapshot, Status,
                   TeacherUsageStatementId, CreatedAt
            FROM dbo.VideoUsageFees
            WHERE TeacherUsageStatementId = @TeacherUsageStatementId
            ORDER BY VideoUsageFeeId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherUsageStatementId", SqlDbType.BigInt, statementId);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<VideoUsageFee> items = new List<VideoUsageFee>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(Map(reader));
        }

        return items;
    }

    private static VideoUsageFee Map(SqlDataReader reader)
    {
        return new VideoUsageFee
        {
            VideoUsageFeeId = reader.GetInt64(0),
            VideoId = reader.IsDBNull(1) ? null : reader.GetInt64(1),
            VideoIdSnapshot = reader.GetInt64(2),
            VideoTitleSnapshot = reader.GetString(3),
            TeacherSpaceId = reader.IsDBNull(4) ? null : reader.GetInt64(4),
            TeacherSpaceIdSnapshot = reader.GetInt64(5),
            TeacherPersonIdSnapshot = reader.GetInt64(6),
            TeacherNameSnapshot = reader.GetString(7),
            FeeAmountSnapshot = reader.GetDecimal(8),
            Status = reader.GetString(9),
            TeacherUsageStatementId = reader.IsDBNull(10) ? null : reader.GetInt64(10),
            CreatedAt = reader.GetDateTime(11)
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
        if (size > 0)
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
