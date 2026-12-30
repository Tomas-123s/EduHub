using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

public static class TeacherSpaceRating
{
    public static async Task<byte?> GetAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long studentPersonId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"SELECT Rating FROM dbo.TeacherSpaceRatings
            WHERE TeacherSpaceId = @TeacherSpaceId AND StudentPersonId = @StudentPersonId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@TeacherSpaceId", SqlDbType.BigInt).Value = teacherSpaceId;
        command.Parameters.Add("@StudentPersonId", SqlDbType.BigInt).Value = studentPersonId;
        object? result = await command.ExecuteScalarAsync(cancellationToken);
        return result is null || result == DBNull.Value ? null : Convert.ToByte(result);
    }

    public static async Task SaveAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long studentPersonId,
        byte rating,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            UPDATE dbo.TeacherSpaceRatings WITH (UPDLOCK, SERIALIZABLE)
            SET Rating = @Rating, UpdatedAt = SYSUTCDATETIME()
            WHERE TeacherSpaceId = @TeacherSpaceId AND StudentPersonId = @StudentPersonId;
            IF @@ROWCOUNT = 0
                INSERT dbo.TeacherSpaceRatings (TeacherSpaceId, StudentPersonId, Rating)
                VALUES (@TeacherSpaceId, @StudentPersonId, @Rating);
            COMMIT TRANSACTION;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@TeacherSpaceId", SqlDbType.BigInt).Value = teacherSpaceId;
        command.Parameters.Add("@StudentPersonId", SqlDbType.BigInt).Value = studentPersonId;
        command.Parameters.Add("@Rating", SqlDbType.TinyInt).Value = rating;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
