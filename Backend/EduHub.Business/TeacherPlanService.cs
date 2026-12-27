using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages teacher subscription plans and their configurable quota limits.
/// NULL means unlimited. Plans are deactivated instead of deleted to preserve history.
/// </summary>
public class TeacherPlanService
{
    public long Create(
        DatabaseConnectionFactory connectionFactory,
        string name,
        decimal price,
        short durationDays,
        int? maxStudents,
        int? maxVideos,
        decimal? maxStorageGB,
        int? maxCourses,
        bool isActive = true)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherPlan plan = new TeacherPlan
        {
            Name = name?.Trim() ?? string.Empty,
            Price = price,
            DurationDays = durationDays,
            MaxStudents = maxStudents,
            MaxVideos = maxVideos,
            MaxStorageGB = maxStorageGB,
            MaxCourses = maxCourses,
            IsActive = isActive
        };

        Validate(plan);
        return TeacherPlan.Insert(connectionFactory, plan);
    }

    public bool Update(DatabaseConnectionFactory connectionFactory, TeacherPlan plan)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(plan);

        if (plan.TeacherPlanId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(plan), "TeacherPlanId must be positive.");
        }

        TeacherPlan normalized = new TeacherPlan
        {
            TeacherPlanId = plan.TeacherPlanId,
            Name = plan.Name?.Trim() ?? string.Empty,
            Price = plan.Price,
            DurationDays = plan.DurationDays,
            MaxStudents = plan.MaxStudents,
            MaxVideos = plan.MaxVideos,
            MaxStorageGB = plan.MaxStorageGB,
            MaxCourses = plan.MaxCourses,
            IsActive = plan.IsActive
        };

        Validate(normalized);
        return TeacherPlan.Update(connectionFactory, normalized);
    }

    public bool SetActive(
        DatabaseConnectionFactory connectionFactory,
        long teacherPlanId,
        bool isActive)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherPlan? plan = TeacherPlan.GetById(connectionFactory, teacherPlanId);
        if (plan is null)
        {
            return false;
        }

        plan.IsActive = isActive;
        return TeacherPlan.Update(connectionFactory, plan);
    }

    public TeacherPlan? GetById(DatabaseConnectionFactory connectionFactory, long teacherPlanId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return TeacherPlan.GetById(connectionFactory, teacherPlanId);
    }

    public List<TeacherPlan> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return TeacherPlan.GetAll(connectionFactory);
    }

    private static void Validate(TeacherPlan plan)
    {
        if (string.IsNullOrWhiteSpace(plan.Name) || plan.Name.Length > 100)
        {
            throw new ArgumentException("Plan name is required and must be 100 characters or fewer.");
        }

        if (plan.Price < 0)
        {
            throw new ArgumentException("Plan price cannot be negative.");
        }

        if (plan.DurationDays <= 0)
        {
            throw new ArgumentException("Plan duration must be greater than zero days.");
        }

        if (plan.MaxStudents is < 0 ||
            plan.MaxVideos is < 0 ||
            plan.MaxStorageGB is < 0 ||
            plan.MaxCourses is < 0)
        {
            throw new ArgumentException("Plan quota limits cannot be negative. Use NULL for unlimited.");
        }
    }
}
