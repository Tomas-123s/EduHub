using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Records each time a student starts a video and enforces the lifetime start limit.
/// </summary>
public static class VideoPlaybackAttempt
{
    public const int MaximumStarts = 3;

    /// <summary>
    /// Adds one start when fewer than three starts have been recorded.
    /// Returns the number of starts still available, or null when the limit is reached.
    /// </summary>
    public static async Task<int?> TryRecordStartAsync(
        DatabaseConnectionFactory connectionFactory,
        long videoId,
        long studentPersonId,
        CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlTransaction transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        const string countSql = @"
            SELECT COUNT(*)
            FROM dbo.VideoPlaybackAttempts WITH (UPDLOCK, HOLDLOCK)
            WHERE VideoId = @VideoId AND StudentPersonId = @StudentPersonId;";

        int starts;
        await using (SqlCommand countCommand = new SqlCommand(countSql, connection, transaction))
        {
            AddParameter(countCommand, "@VideoId", SqlDbType.BigInt, videoId);
            AddParameter(countCommand, "@StudentPersonId", SqlDbType.BigInt, studentPersonId);
            starts = Convert.ToInt32(await countCommand.ExecuteScalarAsync(cancellationToken));
        }

        if (starts >= MaximumStarts)
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }

        const string insertSql = @"
            INSERT INTO dbo.VideoPlaybackAttempts (VideoId, StudentPersonId)
            VALUES (@VideoId, @StudentPersonId);";
        await using (SqlCommand insertCommand = new SqlCommand(insertSql, connection, transaction))
        {
            AddParameter(insertCommand, "@VideoId", SqlDbType.BigInt, videoId);
            AddParameter(insertCommand, "@StudentPersonId", SqlDbType.BigInt, studentPersonId);
            await insertCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return MaximumStarts - starts - 1;
    }

    private static void AddParameter(SqlCommand command, string name, SqlDbType type, object value)
    {
        command.Parameters.Add(name, type).Value = value;
    }
}
