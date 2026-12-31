using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

public sealed class TrackedStudent
{
    public long PersonId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? StudyYear { get; set; }
    public string? LastLesson { get; set; }
    public DateTime? LastVideoStartedAt { get; set; }
    public int OnlineCourses { get; set; }
    public int OfflineCourses { get; set; }
    public string? TeacherNames { get; set; }
}

public sealed class StudentCourseProgress
{
    public long CourseEnrollmentId { get; set; }
    public long CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime EnrolledAt { get; set; }
}

public sealed class StudentLessonProgress
{
    public long CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public string SectionTitle { get; set; } = string.Empty;
    public string LessonTitle { get; set; } = string.Empty;
    public int Starts { get; set; }
    public DateTime LastStartedAt { get; set; }
}

public sealed class StudentAssessmentResult
{
    public string CourseTitle { get; set; } = string.Empty;
    public string AssessmentTitle { get; set; } = string.Empty;
    public string AssessmentType { get; set; } = string.Empty;
    public byte AttemptNumber { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal? EarnedMarks { get; set; }
    public decimal? TotalMarks { get; set; }
    public string GradingStatus { get; set; } = string.Empty;
}

public sealed class StudentTeacherLink
{
    public long TeacherSpaceId { get; set; }
    public string TeacherSpaceName { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string TeacherPhone { get; set; } = string.Empty;
    public string MembershipStatus { get; set; } = string.Empty;
    public DateTime JoinedAt { get; set; }
}

public sealed class StudentTrackingDetails
{
    public TrackedStudent Student { get; set; } = new();
    public List<StudentCourseProgress> Courses { get; set; } = new();
    public List<StudentLessonProgress> StartedLessons { get; set; } = new();
    public List<StudentAssessmentResult> AssessmentResults { get; set; } = new();
    public List<StudentTeacherLink> Teachers { get; set; } = new();
}

public static class StudentTracking
{
    public static async Task<List<TrackedStudent>> GetListAsync(
        DatabaseConnectionFactory factory, long? teacherSpaceId, string mode, CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT p.PersonId, p.FullName, p.Phone, sy.Name,
                   lastLesson.LessonTitle, lastLesson.LastStartedAt,
                   COALESCE(enrollments.OnlineCourses, 0), COALESCE(enrollments.OfflineCourses, 0),
                   teacherNames.TeacherNames
            FROM dbo.StudentProfiles sp
            INNER JOIN dbo.People p ON p.PersonId = sp.PersonId
            LEFT JOIN dbo.StudyYears sy ON sy.StudyYearId = sp.CurrentStudyYearId
            LEFT JOIN (
                SELECT sm.PersonId,
                       SUM(CASE WHEN ce.Mode = N'Online' AND ce.Status IN (N'Active',N'Completed') THEN 1 ELSE 0 END) OnlineCourses,
                       SUM(CASE WHEN ce.Mode = N'Offline' AND ce.Status IN (N'Active',N'Completed') THEN 1 ELSE 0 END) OfflineCourses
                FROM dbo.SpaceMembers sm INNER JOIN dbo.Roles r ON r.RoleId = sm.RoleId
                LEFT JOIN dbo.CourseEnrollments ce ON ce.SpaceMemberId = sm.SpaceMemberId
                WHERE r.Name = N'Student' AND r.Scope = N'TeacherSpace'
                GROUP BY sm.PersonId
            ) enrollments ON enrollments.PersonId = p.PersonId
            OUTER APPLY (
                SELECT TOP (1) l.Title LessonTitle, vpa.StartedAt LastStartedAt
                FROM dbo.VideoPlaybackAttempts vpa
                INNER JOIN dbo.Videos v ON v.VideoId = vpa.VideoId
                INNER JOIN dbo.Lessons l ON l.LessonId = v.LessonId
                INNER JOIN dbo.CourseSections cs ON cs.CourseSectionId = l.CourseSectionId
                INNER JOIN dbo.Courses c ON c.CourseId = cs.CourseId
                WHERE vpa.StudentPersonId = p.PersonId
                  AND (@TeacherSpaceId IS NULL OR c.TeacherSpaceId = @TeacherSpaceId)
                ORDER BY vpa.StartedAt DESC
            ) lastLesson
            OUTER APPLY (
                SELECT STRING_AGG(t.FullName, N'، ') TeacherNames
                FROM dbo.SpaceMembers sm2
                INNER JOIN dbo.Roles r2 ON r2.RoleId = sm2.RoleId AND r2.Name = N'Student' AND r2.Scope = N'TeacherSpace'
                INNER JOIN dbo.TeacherSpaces ts ON ts.TeacherSpaceId = sm2.TeacherSpaceId
                INNER JOIN dbo.People t ON t.PersonId = ts.OwnerPersonId
                WHERE sm2.PersonId = p.PersonId AND sm2.Status = N'Active'
                  AND (@TeacherSpaceId IS NULL OR sm2.TeacherSpaceId = @TeacherSpaceId)
            ) teacherNames
            WHERE (@TeacherSpaceId IS NULL OR EXISTS (
                SELECT 1 FROM dbo.SpaceMembers sm3 INNER JOIN dbo.Roles r3 ON r3.RoleId=sm3.RoleId
                WHERE sm3.PersonId=p.PersonId AND sm3.TeacherSpaceId=@TeacherSpaceId
                  AND sm3.Status=N'Active' AND r3.Name=N'Student' AND r3.Scope=N'TeacherSpace'))
              AND (@Mode = N'All' OR EXISTS (
                SELECT 1 FROM dbo.SpaceMembers sm4 INNER JOIN dbo.CourseEnrollments ce4 ON ce4.SpaceMemberId=sm4.SpaceMemberId
                INNER JOIN dbo.Roles r4 ON r4.RoleId=sm4.RoleId
                WHERE sm4.PersonId=p.PersonId AND (@TeacherSpaceId IS NULL OR sm4.TeacherSpaceId=@TeacherSpaceId)
                  AND r4.Name=N'Student' AND r4.Scope=N'TeacherSpace'
                  AND ce4.Status IN (N'Active',N'Completed') AND ce4.Mode=@Mode))
            ORDER BY p.FullName, p.PersonId;";

        await using SqlConnection connection = factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new(sql, connection);
        command.Parameters.Add("@TeacherSpaceId", SqlDbType.BigInt).Value = (object?)teacherSpaceId ?? DBNull.Value;
        command.Parameters.Add("@Mode", SqlDbType.NVarChar, 10).Value = mode;
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<TrackedStudent> students = new();
        while (await reader.ReadAsync(cancellationToken))
        {
            students.Add(new TrackedStudent
            {
                PersonId = reader.GetInt64(0), FullName = reader.GetString(1), Phone = reader.GetString(2),
                StudyYear = reader.IsDBNull(3) ? null : reader.GetString(3),
                LastLesson = reader.IsDBNull(4) ? null : reader.GetString(4),
                LastVideoStartedAt = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
                OnlineCourses = reader.GetInt32(6), OfflineCourses = reader.GetInt32(7),
                TeacherNames = reader.IsDBNull(8) ? null : reader.GetString(8)
            });
        }
        return students;
    }

    public static async Task<StudentTrackingDetails?> GetDetailsAsync(
        DatabaseConnectionFactory factory, long personId, long? teacherSpaceId, CancellationToken cancellationToken)
    {
        List<TrackedStudent> found = await GetStudentIdentityAsync(factory, personId, cancellationToken);
        if (found.Count == 0) return null;
        StudentTrackingDetails details = new() { Student = found[0] };

        const string courseSql = @"
            SELECT ce.CourseEnrollmentId, c.CourseId, c.Title, ce.Mode, ce.Status, ce.EnrolledAt
            FROM dbo.CourseEnrollments ce INNER JOIN dbo.SpaceMembers sm ON sm.SpaceMemberId=ce.SpaceMemberId
            INNER JOIN dbo.Roles r ON r.RoleId=sm.RoleId AND r.Name=N'Student' AND r.Scope=N'TeacherSpace'
            INNER JOIN dbo.Courses c ON c.CourseId=ce.CourseId
            WHERE sm.PersonId=@PersonId AND (@TeacherSpaceId IS NULL OR sm.TeacherSpaceId=@TeacherSpaceId)
            ORDER BY ce.EnrolledAt DESC;";
        await using SqlConnection connection = factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using (SqlCommand command = new(courseSql, connection))
        {
            AddIds(command, personId, teacherSpaceId);
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) details.Courses.Add(new StudentCourseProgress
            {
                CourseEnrollmentId=reader.GetInt64(0), CourseId=reader.GetInt64(1), CourseTitle=reader.GetString(2),
                Mode=reader.GetString(3), Status=reader.GetString(4), EnrolledAt=reader.GetDateTime(5)
            });
        }

        const string lessonSql = @"
            SELECT c.CourseId,c.Title,cs.Title,l.Title,COUNT(*),MAX(vpa.StartedAt)
            FROM dbo.VideoPlaybackAttempts vpa INNER JOIN dbo.Videos v ON v.VideoId=vpa.VideoId
            INNER JOIN dbo.Lessons l ON l.LessonId=v.LessonId INNER JOIN dbo.CourseSections cs ON cs.CourseSectionId=l.CourseSectionId
            INNER JOIN dbo.Courses c ON c.CourseId=cs.CourseId INNER JOIN dbo.SpaceMembers sm ON sm.PersonId=vpa.StudentPersonId
            WHERE vpa.StudentPersonId=@PersonId AND c.TeacherSpaceId=sm.TeacherSpaceId
              AND (@TeacherSpaceId IS NULL OR c.TeacherSpaceId=@TeacherSpaceId)
            GROUP BY c.CourseId,c.Title,cs.Title,l.Title ORDER BY c.Title,cs.Title,l.Title;";
        await using (SqlCommand command = new(lessonSql, connection))
        {
            AddIds(command, personId, teacherSpaceId);
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) details.StartedLessons.Add(new StudentLessonProgress
            {
                CourseId=reader.GetInt64(0), CourseTitle=reader.GetString(1), SectionTitle=reader.GetString(2),
                LessonTitle=reader.GetString(3), Starts=reader.GetInt32(4), LastStartedAt=reader.GetDateTime(5)
            });
        }

        const string resultSql = @"
            SELECT c.Title,a.Title,a.AssessmentType,aa.AttemptNumber,aa.SubmittedAt,aa.Status,aa.EarnedMarks,aa.TotalMarks,aa.GradingStatus
            FROM dbo.AssessmentAttempts aa INNER JOIN dbo.Assessments a ON a.AssessmentId=aa.AssessmentId
            INNER JOIN dbo.CourseEnrollments ce ON ce.CourseEnrollmentId=aa.CourseEnrollmentId
            INNER JOIN dbo.SpaceMembers sm ON sm.SpaceMemberId=ce.SpaceMemberId INNER JOIN dbo.Courses c ON c.CourseId=a.CourseId
            WHERE sm.PersonId=@PersonId AND (@TeacherSpaceId IS NULL OR sm.TeacherSpaceId=@TeacherSpaceId)
            ORDER BY aa.SubmittedAt DESC,aa.AssessmentAttemptId DESC;";
        await using (SqlCommand command = new(resultSql, connection))
        {
            AddIds(command, personId, teacherSpaceId);
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) details.AssessmentResults.Add(new StudentAssessmentResult
            {
                CourseTitle=reader.GetString(0), AssessmentTitle=reader.GetString(1), AssessmentType=reader.GetString(2),
                AttemptNumber=reader.GetByte(3), SubmittedAt=reader.IsDBNull(4)?null:reader.GetDateTime(4), Status=reader.GetString(5),
                EarnedMarks=reader.IsDBNull(6)?null:reader.GetDecimal(6), TotalMarks=reader.IsDBNull(7)?null:reader.GetDecimal(7),
                GradingStatus=reader.GetString(8)
            });
        }

        if (teacherSpaceId is null)
        {
            const string teacherSql = @"
                SELECT ts.TeacherSpaceId,ts.Name,t.FullName,t.Phone,sm.Status,sm.JoinedAt
                FROM dbo.SpaceMembers sm INNER JOIN dbo.Roles r ON r.RoleId=sm.RoleId AND r.Name=N'Student' AND r.Scope=N'TeacherSpace'
                INNER JOIN dbo.TeacherSpaces ts ON ts.TeacherSpaceId=sm.TeacherSpaceId INNER JOIN dbo.People t ON t.PersonId=ts.OwnerPersonId
                WHERE sm.PersonId=@PersonId ORDER BY sm.JoinedAt DESC;";
            await using SqlCommand command = new(teacherSql, connection);
            command.Parameters.Add("@PersonId", SqlDbType.BigInt).Value = personId;
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) details.Teachers.Add(new StudentTeacherLink
            {
                TeacherSpaceId=reader.GetInt64(0),TeacherSpaceName=reader.GetString(1),TeacherName=reader.GetString(2),
                TeacherPhone=reader.GetString(3),MembershipStatus=reader.GetString(4),JoinedAt=reader.GetDateTime(5)
            });
        }
        else
        {
            details.Teachers.Add(await GetTeacherLinkAsync(factory, personId, teacherSpaceId.Value, cancellationToken));
        }
        return details;
    }

    private static async Task<List<TrackedStudent>> GetStudentIdentityAsync(DatabaseConnectionFactory factory,long personId,CancellationToken cancellationToken)
    {
        await using SqlConnection connection=factory.CreateConnection(); await connection.OpenAsync(cancellationToken);
        await using SqlCommand command=new("SELECT p.PersonId,p.FullName,p.Phone,sy.Name FROM dbo.People p INNER JOIN dbo.StudentProfiles sp ON sp.PersonId=p.PersonId LEFT JOIN dbo.StudyYears sy ON sy.StudyYearId=sp.CurrentStudyYearId WHERE p.PersonId=@Id",connection);
        command.Parameters.Add("@Id",SqlDbType.BigInt).Value=personId;
        await using SqlDataReader reader=await command.ExecuteReaderAsync(cancellationToken);
        List<TrackedStudent> result=new(); if(await reader.ReadAsync(cancellationToken)) result.Add(new(){PersonId=reader.GetInt64(0),FullName=reader.GetString(1),Phone=reader.GetString(2),StudyYear=reader.IsDBNull(3)?null:reader.GetString(3)}); return result;
    }

    private static async Task<StudentTeacherLink> GetTeacherLinkAsync(DatabaseConnectionFactory factory,long personId,long spaceId,CancellationToken cancellationToken)
    {
        await using SqlConnection connection=factory.CreateConnection();await connection.OpenAsync(cancellationToken);
        await using SqlCommand command=new("SELECT ts.TeacherSpaceId,ts.Name,p.FullName,p.Phone,sm.Status,sm.JoinedAt FROM dbo.SpaceMembers sm INNER JOIN dbo.TeacherSpaces ts ON ts.TeacherSpaceId=sm.TeacherSpaceId INNER JOIN dbo.People p ON p.PersonId=ts.OwnerPersonId WHERE sm.PersonId=@PersonId AND sm.TeacherSpaceId=@SpaceId",connection);
        command.Parameters.Add("@PersonId",SqlDbType.BigInt).Value=personId;
        command.Parameters.Add("@SpaceId",SqlDbType.BigInt).Value=spaceId;
        await using SqlDataReader reader=await command.ExecuteReaderAsync(cancellationToken);
        if(!await reader.ReadAsync(cancellationToken)) return new(); return new(){TeacherSpaceId=reader.GetInt64(0),TeacherSpaceName=reader.GetString(1),TeacherName=reader.GetString(2),TeacherPhone=reader.GetString(3),MembershipStatus=reader.GetString(4),JoinedAt=reader.GetDateTime(5)};
    }

    private static void AddIds(SqlCommand command,long personId,long? teacherSpaceId)
    { command.Parameters.Add("@PersonId",SqlDbType.BigInt).Value=personId;command.Parameters.Add("@TeacherSpaceId",SqlDbType.BigInt).Value=(object?)teacherSpaceId??DBNull.Value; }
}
