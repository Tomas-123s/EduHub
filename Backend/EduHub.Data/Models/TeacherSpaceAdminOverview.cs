using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

public class TeacherSpaceAdminOverview
{
    public long TeacherSpaceId { get; set; }
    public string SpaceName { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool HasTeacherImage { get; set; }
    public decimal AverageRating { get; set; }
    public int RatingCount { get; set; }
    public int ActiveStudentMembers { get; set; }
    public int ActiveOnlineEnrollments { get; set; }
    public int ActiveOfflineEnrollments { get; set; }
    public int CourseCount { get; set; }
    public int PublishedCourseCount { get; set; }
    public decimal UnbilledVideoFeesAmount { get; set; }
    public int OutstandingUsageStatementCount { get; set; }
    public decimal OutstandingUsageStatementAmount { get; set; }

    public static async Task<TeacherSpaceAdminOverview?> GetAsync(DatabaseConnectionFactory connectionFactory, long teacherSpaceId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT ts.TeacherSpaceId, ts.Name, p.FullName, ts.Description, ts.Status,
                CASE WHEN ts.TeacherImageData IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END,
                COALESCE(rating.AverageRating, CAST(0 AS DECIMAL(3,2))), COALESCE(rating.RatingCount, 0),
                (SELECT COUNT(*) FROM dbo.SpaceMembers sm
                 INNER JOIN dbo.UserAccounts ua ON ua.PersonId = sm.PersonId
                 WHERE sm.TeacherSpaceId = ts.TeacherSpaceId AND sm.Status = N'Active'
                   AND (sm.AccessExpiresAt IS NULL OR sm.AccessExpiresAt > SYSUTCDATETIME())
                   AND ua.AccountType = N'Student' AND ua.AccountStatus = N'Active') AS ActiveStudentMembers,
                (SELECT COUNT(*) FROM dbo.CourseEnrollments ce
                 INNER JOIN dbo.Courses c ON c.CourseId = ce.CourseId
                 WHERE c.TeacherSpaceId = ts.TeacherSpaceId AND c.IsDeleted = 0
                   AND ce.Status = N'Active' AND ce.Mode = N'Online') AS ActiveOnlineEnrollments,
                (SELECT COUNT(*) FROM dbo.CourseEnrollments ce
                 INNER JOIN dbo.Courses c ON c.CourseId = ce.CourseId
                 WHERE c.TeacherSpaceId = ts.TeacherSpaceId AND c.IsDeleted = 0
                   AND ce.Status = N'Active' AND ce.Mode = N'Offline') AS ActiveOfflineEnrollments,
                (SELECT COUNT(*) FROM dbo.Courses c
                 WHERE c.TeacherSpaceId = ts.TeacherSpaceId AND c.IsDeleted = 0) AS CourseCount,
                (SELECT COUNT(*) FROM dbo.Courses c
                 WHERE c.TeacherSpaceId = ts.TeacherSpaceId AND c.IsDeleted = 0 AND c.IsPublished = 1) AS PublishedCourseCount,
                COALESCE((SELECT SUM(f.FeeAmountSnapshot) FROM dbo.VideoUsageFees f
                 WHERE f.TeacherSpaceIdSnapshot = ts.TeacherSpaceId AND f.Status = N'Unbilled'), 0) AS UnbilledVideoFeesAmount,
                (SELECT COUNT(*) FROM dbo.TeacherUsageStatements us
                 WHERE us.TeacherSpaceIdSnapshot = ts.TeacherSpaceId AND us.Status IN (N'Generated', N'PendingPayment')) AS OutstandingUsageStatementCount,
                COALESCE((SELECT SUM(us.TotalVideoFeeAmount) FROM dbo.TeacherUsageStatements us
                 WHERE us.TeacherSpaceIdSnapshot = ts.TeacherSpaceId AND us.Status IN (N'Generated', N'PendingPayment')), 0) AS OutstandingUsageStatementAmount
            FROM dbo.TeacherSpaces ts
            INNER JOIN dbo.People p ON p.PersonId = ts.OwnerPersonId
            OUTER APPLY
            (
                SELECT CAST(AVG(CAST(r.Rating AS DECIMAL(4,2))) AS DECIMAL(3,2)) AS AverageRating,
                       COUNT(*) AS RatingCount
                FROM dbo.TeacherSpaceRatings r WHERE r.TeacherSpaceId = ts.TeacherSpaceId
            ) rating
            WHERE ts.TeacherSpaceId = @TeacherSpaceId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@TeacherSpaceId", SqlDbType.BigInt).Value = teacherSpaceId;
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;

        return new TeacherSpaceAdminOverview
        {
            TeacherSpaceId = reader.GetInt64(0),
            SpaceName = reader.GetString(1),
            TeacherName = reader.GetString(2),
            Description = reader.IsDBNull(3) ? null : reader.GetString(3),
            Status = reader.GetString(4),
            HasTeacherImage = reader.GetBoolean(5),
            AverageRating = reader.GetDecimal(6),
            RatingCount = reader.GetInt32(7),
            ActiveStudentMembers = reader.GetInt32(8),
            ActiveOnlineEnrollments = reader.GetInt32(9),
            ActiveOfflineEnrollments = reader.GetInt32(10),
            CourseCount = reader.GetInt32(11),
            PublishedCourseCount = reader.GetInt32(12),
            UnbilledVideoFeesAmount = reader.GetDecimal(13),
            OutstandingUsageStatementCount = reader.GetInt32(14),
            OutstandingUsageStatementAmount = reader.GetDecimal(15),
        };
    }
}
