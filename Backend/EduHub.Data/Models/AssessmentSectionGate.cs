using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Connects a published assessment to the course section it unlocks.
/// </summary>
public class AssessmentSectionGate
{
    public long AssessmentId { get; set; }
    public long CourseSectionId { get; set; }
    public decimal RequiredScorePercentage { get; set; }
    public string? AssessmentTitle { get; set; }
    public string? CourseSectionTitle { get; set; }

    public static async Task<AssessmentSectionGate?> GetByAssessmentIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT g.AssessmentId, g.CourseSectionId, g.RequiredScorePercentage,
                   a.Title, s.Title
            FROM dbo.AssessmentSectionGates g
            INNER JOIN dbo.Assessments a ON a.AssessmentId = g.AssessmentId
            INNER JOIN dbo.CourseSections s ON s.CourseSectionId = g.CourseSectionId
            WHERE g.AssessmentId = @AssessmentId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@AssessmentId", SqlDbType.BigInt).Value = assessmentId;
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public static async Task<AssessmentSectionGate?> GetByCourseSectionIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseSectionId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT g.AssessmentId, g.CourseSectionId, g.RequiredScorePercentage,
                   a.Title, s.Title
            FROM dbo.AssessmentSectionGates g
            INNER JOIN dbo.Assessments a ON a.AssessmentId = g.AssessmentId
            INNER JOIN dbo.CourseSections s ON s.CourseSectionId = g.CourseSectionId
            WHERE g.CourseSectionId = @CourseSectionId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@CourseSectionId", SqlDbType.BigInt).Value = courseSectionId;
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public static async Task<List<AssessmentSectionGate>> GetByCourseIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT g.AssessmentId, g.CourseSectionId, g.RequiredScorePercentage,
                   a.Title, s.Title
            FROM dbo.AssessmentSectionGates g
            INNER JOIN dbo.Assessments a ON a.AssessmentId = g.AssessmentId
            INNER JOIN dbo.CourseSections s ON s.CourseSectionId = g.CourseSectionId
            WHERE s.CourseId = @CourseId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@CourseId", SqlDbType.BigInt).Value = courseId;
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<AssessmentSectionGate> items = new List<AssessmentSectionGate>();
        while (await reader.ReadAsync(cancellationToken)) items.Add(Map(reader));
        return items;
    }

    public static async Task SaveAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        long courseSectionId,
        decimal requiredScorePercentage,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE dbo.AssessmentSectionGates
            SET CourseSectionId = @CourseSectionId,
                RequiredScorePercentage = @RequiredScorePercentage,
                UpdatedAt = SYSUTCDATETIME()
            WHERE AssessmentId = @AssessmentId;

            IF @@ROWCOUNT = 0
            BEGIN
                INSERT INTO dbo.AssessmentSectionGates
                    (AssessmentId, CourseSectionId, RequiredScorePercentage)
                VALUES (@AssessmentId, @CourseSectionId, @RequiredScorePercentage);
            END;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@AssessmentId", SqlDbType.BigInt).Value = assessmentId;
        command.Parameters.Add("@CourseSectionId", SqlDbType.BigInt).Value = courseSectionId;
        SqlParameter percentage = command.Parameters.Add("@RequiredScorePercentage", SqlDbType.Decimal);
        percentage.Precision = 5;
        percentage.Scale = 2;
        percentage.Value = requiredScorePercentage;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM dbo.AssessmentSectionGates WHERE AssessmentId = @AssessmentId;";
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@AssessmentId", SqlDbType.BigInt).Value = assessmentId;
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static AssessmentSectionGate Map(SqlDataReader reader) => new AssessmentSectionGate
    {
        AssessmentId = reader.GetInt64(0),
        CourseSectionId = reader.GetInt64(1),
        RequiredScorePercentage = reader.GetDecimal(2),
        AssessmentTitle = reader.GetString(3),
        CourseSectionTitle = reader.GetString(4)
    };
}
