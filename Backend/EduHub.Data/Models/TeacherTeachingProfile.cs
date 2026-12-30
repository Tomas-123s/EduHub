using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

public class TeacherTeachingProfile
{
    public long PersonId { get; set; }
    public string? SubjectName { get; set; }
    public List<string> Stages { get; set; } = new List<string>();
    public bool IsConfigured => !string.IsNullOrWhiteSpace(SubjectName) && Stages.Count > 0;

    public static async Task<TeacherTeachingProfile?> GetAsync(DatabaseConnectionFactory connectionFactory, long personId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT tp.PersonId, tp.SubjectName, ts.Stage
            FROM dbo.TeacherProfiles tp
            LEFT JOIN dbo.TeacherTeachingStages ts ON ts.PersonId = tp.PersonId
            WHERE tp.PersonId = @PersonId
            ORDER BY ts.Stage;";
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@PersonId", SqlDbType.BigInt).Value = personId;
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        TeacherTeachingProfile? profile = null;
        while (await reader.ReadAsync(cancellationToken))
        {
            profile ??= new TeacherTeachingProfile
            {
                PersonId = reader.GetInt64(0),
                SubjectName = reader.IsDBNull(1) ? null : reader.GetString(1),
            };
            if (!reader.IsDBNull(2)) profile.Stages.Add(reader.GetString(2));
        }
        return profile;
    }

    public static async Task SaveAsync(DatabaseConnectionFactory connectionFactory, long personId, string subjectName, IReadOnlyCollection<string> stages, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlTransaction transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
        try
        {
            const string usedStagesSql = @"
                SELECT DISTINCT sy.Stage
                FROM dbo.TeacherSpaces sp
                INNER JOIN dbo.Courses c ON c.TeacherSpaceId = sp.TeacherSpaceId AND c.IsDeleted = 0
                INNER JOIN dbo.CourseStudyYears csy ON csy.CourseId = c.CourseId
                INNER JOIN dbo.StudyYears sy ON sy.StudyYearId = csy.StudyYearId
                WHERE sp.OwnerPersonId = @PersonId;";
            await using (SqlCommand used = new SqlCommand(usedStagesSql, connection, transaction))
            {
                used.Parameters.Add("@PersonId", SqlDbType.BigInt).Value = personId;
                await using SqlDataReader reader = await used.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    if (!stages.Contains(reader.GetString(0), StringComparer.Ordinal))
                        throw new InvalidOperationException("A teaching stage cannot be removed while an existing course targets it.");
                }
            }

            const string updateSql = @"UPDATE dbo.TeacherProfiles SET SubjectName = @SubjectName WHERE PersonId = @PersonId;";
            await using (SqlCommand update = new SqlCommand(updateSql, connection, transaction))
            {
                update.Parameters.Add("@PersonId", SqlDbType.BigInt).Value = personId;
                update.Parameters.Add("@SubjectName", SqlDbType.NVarChar, 100).Value = subjectName;
                if (await update.ExecuteNonQueryAsync(cancellationToken) == 0) throw new KeyNotFoundException("Teacher profile was not found.");
            }

            await using (SqlCommand delete = new SqlCommand("DELETE FROM dbo.TeacherTeachingStages WHERE PersonId = @PersonId;", connection, transaction))
            {
                delete.Parameters.Add("@PersonId", SqlDbType.BigInt).Value = personId;
                await delete.ExecuteNonQueryAsync(cancellationToken);
            }

            foreach (string stage in stages)
            {
                await using SqlCommand insert = new SqlCommand("INSERT dbo.TeacherTeachingStages (PersonId, Stage) VALUES (@PersonId, @Stage);", connection, transaction);
                insert.Parameters.Add("@PersonId", SqlDbType.BigInt).Value = personId;
                insert.Parameters.Add("@Stage", SqlDbType.NVarChar, 20).Value = stage;
                await insert.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
