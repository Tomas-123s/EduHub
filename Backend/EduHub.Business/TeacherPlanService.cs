using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages teacher subscription plans and their configurable quota limits.
/// NULL means unlimited. Plans are deactivated instead of deleted to preserve history.
/// </summary>
public class TeacherPlanService
{
    public async Task<long> CreateAsync(
        DatabaseConnectionFactory connectionFactory,
        string name,
        decimal price,
        short durationDays,
        int? maxStudents,
        int? maxVideos,
        decimal? maxStorageGB,
        int? maxCourses,
        bool isActive = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherPlan plan = new TeacherPlan
        {
            Name = InputValidator.RequireText(name, nameof(name), 100),
            Price = price,
            DurationDays = durationDays,
            MaxStudents = maxStudents,
            MaxVideos = maxVideos,
            MaxStorageGB = maxStorageGB,
            MaxCourses = maxCourses,
            IsActive = isActive
        };

        Validate(plan);
        return await TeacherPlan.InsertAsync(connectionFactory, plan, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Updates a plan using explicit editable fields.
    /// </summary>
    public async Task<bool> UpdateAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherPlanId,
        string name,
        decimal price,
        short durationDays,
        int? maxStudents,
        int? maxVideos,
        decimal? maxStorageGB,
        int? maxCourses,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (teacherPlanId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(teacherPlanId), "TeacherPlanId must be positive.");
        }

        TeacherPlan normalized = new TeacherPlan
        {
            TeacherPlanId = teacherPlanId,
            Name = InputValidator.RequireText(name, nameof(name), 100),
            Price = price,
            DurationDays = durationDays,
            MaxStudents = maxStudents,
            MaxVideos = maxVideos,
            MaxStorageGB = maxStorageGB,
            MaxCourses = maxCourses,
            IsActive = isActive
        };

        Validate(normalized);
        return await TeacherPlan.UpdateAsync(connectionFactory, normalized, cancellationToken: cancellationToken);
    }

    public async Task<bool> SetActiveAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherPlanId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherPlan? plan = await TeacherPlan.GetByIdAsync(connectionFactory, teacherPlanId, cancellationToken: cancellationToken);
        if (plan is null)
        {
            return false;
        }

        plan.IsActive = isActive;
        return await TeacherPlan.UpdateAsync(connectionFactory, plan, cancellationToken: cancellationToken);
    }

    public async Task<TeacherPlan?> GetByIdAsync(DatabaseConnectionFactory connectionFactory, long teacherPlanId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await TeacherPlan.GetByIdAsync(connectionFactory, teacherPlanId, cancellationToken: cancellationToken);
    }

    public async Task<List<TeacherPlan>> GetAllAsync(DatabaseConnectionFactory connectionFactory, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await TeacherPlan.GetAllAsync(connectionFactory, cancellationToken: cancellationToken);
    }

    private static void Validate(TeacherPlan plan)
    {
        if (plan.Price < 0)
        {
            throw new ArgumentException("Plan price cannot be negative.", nameof(plan));
        }

        if (plan.DurationDays <= 0)
        {
            throw new ArgumentException("Plan duration must be greater than zero days.", nameof(plan));
        }

        if (plan.MaxStudents is < 0 ||
            plan.MaxVideos is < 0 ||
            plan.MaxStorageGB is < 0 ||
            plan.MaxCourses is < 0)
        {
            throw new ArgumentException("Plan quota limits cannot be negative. Use NULL for unlimited.", nameof(plan));
        }
    }
}
