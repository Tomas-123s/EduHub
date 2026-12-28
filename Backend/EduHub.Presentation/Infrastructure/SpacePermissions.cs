namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// Canonical TeacherSpace permission keys seeded by Database/Scripts/03_SeedRolesAndPermissions.sql.
/// </summary>
public static class SpacePermissions
{
    public const string CoursesManage = "courses.manage";
    public const string ContentManage = "content.manage";
    public const string VideosManage = "videos.manage";
    public const string EnrollmentsManage = "enrollments.manage";
    public const string PaymentsReview = "payments.review";
    public const string DiscountsManage = "discounts.manage";
    public const string AssessmentsManage = "assessments.manage";
    public const string AssessmentsGrade = "assessments.grade";
    public const string PostsManage = "posts.manage";
    public const string MembersManage = "members.manage";
}
