using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages TeacherSpace discounts, their eligible courses, and discount calculations.
/// No discount stacking is allowed; a payment receives at most one discount.
/// </summary>
public class DiscountService
{
    private static readonly string[] DiscountTypes = { "Fixed", "Percentage" };

    public async Task<long> CreateAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string name,
        string discountType,
        decimal discountValue,
        DateTime startsAt,
        DateTime? expiresAt,
        bool isActive = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (await TeacherSpace.GetByIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("The TeacherSpace does not exist.");
        }

        Discount discount = new Discount
        {
            TeacherSpaceId = teacherSpaceId,
            Name = InputValidator.RequireText(name, nameof(name), 150),
            DiscountType = discountType,
            DiscountValue = discountValue,
            StartsAt = startsAt.ToUniversalTime(),
            ExpiresAt = expiresAt?.ToUniversalTime(),
            IsActive = isActive
        };

        Validate(discount);
        return await Discount.InsertAsync(connectionFactory, discount, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Updates an existing discount using explicit editable fields.
    /// </summary>
    public async Task<bool> UpdateAsync(
        DatabaseConnectionFactory connectionFactory,
        long discountId,
        string name,
        string discountType,
        decimal discountValue,
        DateTime startsAt,
        DateTime? expiresAt,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Discount? existing = await Discount.GetByIdAsync(connectionFactory, discountId, cancellationToken: cancellationToken);
        if (existing is null)
        {
            return false;
        }

        existing.Name = InputValidator.RequireText(name, nameof(name), 150);
        existing.DiscountType = discountType;
        existing.DiscountValue = discountValue;
        existing.StartsAt = startsAt.ToUniversalTime();
        existing.ExpiresAt = expiresAt?.ToUniversalTime();
        existing.IsActive = isActive;

        Validate(existing);
        return await Discount.UpdateAsync(connectionFactory, existing, cancellationToken: cancellationToken);
    }

    public async Task<bool> SetActiveAsync(
        DatabaseConnectionFactory connectionFactory,
        long discountId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Discount? discount = await Discount.GetByIdAsync(connectionFactory, discountId, cancellationToken: cancellationToken);
        if (discount is null)
        {
            return false;
        }

        discount.IsActive = isActive;
        return await Discount.UpdateAsync(connectionFactory, discount, cancellationToken: cancellationToken);
    }

    public async Task<bool> AddCourseAsync(
        DatabaseConnectionFactory connectionFactory,
        long discountId,
        long courseId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Discount? discount = await Discount.GetByIdAsync(connectionFactory, discountId, cancellationToken: cancellationToken);
        Course? course = await Course.GetByIdAsync(connectionFactory, courseId, cancellationToken: cancellationToken);
        if (discount is null || course is null || course.IsDeleted)
        {
            throw new InvalidOperationException("The discount or course does not exist.");
        }

        if (discount.TeacherSpaceId != course.TeacherSpaceId)
        {
            throw new InvalidOperationException("The course must belong to the discount's TeacherSpace.");
        }

        if (await DiscountCourse.GetByIdAsync(connectionFactory, discountId, courseId, cancellationToken: cancellationToken) is not null)
        {
            throw new InvalidOperationException("The course is already assigned to this discount.");
        }

        try
        {
            return await DiscountCourse.InsertAsync(
                connectionFactory,
                new DiscountCourse { DiscountId = discountId, CourseId = courseId }, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException("The course is already assigned to this discount.", exception);
        }
    }

    public async Task<bool> RemoveCourseAsync(
        DatabaseConnectionFactory connectionFactory,
        long discountId,
        long courseId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await DiscountCourse.DeleteAsync(connectionFactory, discountId, courseId, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Validates the discount for a specific course and time, then returns the discount amount.
    /// The returned amount never exceeds the original course price.
    /// </summary>
    public async Task<decimal> CalculateDiscountAsync(
        DatabaseConnectionFactory connectionFactory,
        long discountId,
        long courseId,
        decimal originalPrice,
        DateTime? atUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (originalPrice < 0)
        {
            throw new ArgumentException("Original price cannot be negative.", nameof(originalPrice));
        }

        Discount? discount = await Discount.GetByIdAsync(connectionFactory, discountId, cancellationToken: cancellationToken);
        if (discount is null || !discount.IsActive)
        {
            throw new InvalidOperationException("The discount does not exist or is inactive.");
        }

        Course? course = await Course.GetByIdAsync(connectionFactory, courseId, cancellationToken: cancellationToken);
        if (course is null || course.IsDeleted || course.TeacherSpaceId != discount.TeacherSpaceId)
        {
            throw new InvalidOperationException("The discount does not belong to this course's TeacherSpace.");
        }

        if (await DiscountCourse.GetByIdAsync(connectionFactory, discountId, courseId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("This discount is not assigned to the course.");
        }

        DateTime checkTime = (atUtc ?? DateTime.UtcNow).ToUniversalTime();
        if (checkTime < discount.StartsAt ||
            (discount.ExpiresAt is not null && checkTime >= discount.ExpiresAt))
        {
            throw new InvalidOperationException("The discount is not active at this time.");
        }

        decimal amount = discount.DiscountType == "Percentage"
            ? decimal.Round(originalPrice * discount.DiscountValue / 100m, 2, MidpointRounding.AwayFromZero)
            : discount.DiscountValue;

        return Math.Min(originalPrice, amount);
    }

    public async Task<List<Discount>> GetBySpaceAsync(DatabaseConnectionFactory connectionFactory, long teacherSpaceId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await Discount.GetByTeacherSpaceIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken);
    }

    private static void Validate(Discount discount)
    {
        discount.DiscountType = InputValidator.RequireChoice(discount.DiscountType, DiscountTypes, nameof(discount.DiscountType));
        InputValidator.RequireNonNegative(discount.DiscountValue, nameof(discount.DiscountValue));

        if (discount.DiscountType == "Percentage" && discount.DiscountValue > 100)
        {
            throw new ArgumentException("Percentage discount cannot exceed 100.", nameof(discount.DiscountValue));
        }

        if (discount.ExpiresAt is not null && discount.StartsAt >= discount.ExpiresAt)
        {
            throw new ArgumentException("Discount start time must be before its expiration time.", nameof(discount));
        }
    }
}
