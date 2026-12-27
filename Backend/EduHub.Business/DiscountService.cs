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

    public long Create(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string name,
        string discountType,
        decimal discountValue,
        DateTime startsAt,
        DateTime? expiresAt,
        bool isActive = true)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (TeacherSpace.GetById(connectionFactory, teacherSpaceId) is null)
        {
            throw new InvalidOperationException("The TeacherSpace does not exist.");
        }

        Discount discount = new Discount
        {
            TeacherSpaceId = teacherSpaceId,
            Name = name?.Trim() ?? string.Empty,
            DiscountType = discountType,
            DiscountValue = discountValue,
            StartsAt = startsAt.ToUniversalTime(),
            ExpiresAt = expiresAt?.ToUniversalTime(),
            IsActive = isActive
        };

        Validate(discount);
        return Discount.Insert(connectionFactory, discount);
    }

    public bool Update(DatabaseConnectionFactory connectionFactory, Discount discount)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(discount);

        Discount normalized = new Discount
        {
            DiscountId = discount.DiscountId,
            TeacherSpaceId = discount.TeacherSpaceId,
            Name = discount.Name?.Trim() ?? string.Empty,
            DiscountType = discount.DiscountType,
            DiscountValue = discount.DiscountValue,
            StartsAt = discount.StartsAt.ToUniversalTime(),
            ExpiresAt = discount.ExpiresAt?.ToUniversalTime(),
            IsActive = discount.IsActive
        };

        Validate(normalized);
        return Discount.Update(connectionFactory, normalized);
    }

    public bool SetActive(
        DatabaseConnectionFactory connectionFactory,
        long discountId,
        bool isActive)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Discount? discount = Discount.GetById(connectionFactory, discountId);
        if (discount is null)
        {
            return false;
        }

        discount.IsActive = isActive;
        return Discount.Update(connectionFactory, discount);
    }

    public bool AddCourse(
        DatabaseConnectionFactory connectionFactory,
        long discountId,
        long courseId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Discount? discount = Discount.GetById(connectionFactory, discountId);
        Course? course = Course.GetById(connectionFactory, courseId);
        if (discount is null || course is null || course.IsDeleted)
        {
            throw new InvalidOperationException("The discount or course does not exist.");
        }

        if (discount.TeacherSpaceId != course.TeacherSpaceId)
        {
            throw new InvalidOperationException("The course must belong to the discount's TeacherSpace.");
        }

        if (DiscountCourse.GetById(connectionFactory, discountId, courseId) is not null)
        {
            throw new InvalidOperationException("The course is already assigned to this discount.");
        }

        return DiscountCourse.Insert(
            connectionFactory,
            new DiscountCourse { DiscountId = discountId, CourseId = courseId });
    }

    public bool RemoveCourse(
        DatabaseConnectionFactory connectionFactory,
        long discountId,
        long courseId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return DiscountCourse.Delete(connectionFactory, discountId, courseId);
    }

    /// <summary>
    /// Validates the discount for a specific course and time, then returns the discount amount.
    /// The returned amount never exceeds the original course price.
    /// </summary>
    public decimal CalculateDiscount(
        DatabaseConnectionFactory connectionFactory,
        long discountId,
        long courseId,
        decimal originalPrice,
        DateTime? atUtc = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (originalPrice < 0)
        {
            throw new ArgumentException("Original price cannot be negative.", nameof(originalPrice));
        }

        Discount? discount = Discount.GetById(connectionFactory, discountId);
        if (discount is null || !discount.IsActive)
        {
            throw new InvalidOperationException("The discount does not exist or is inactive.");
        }

        Course? course = Course.GetById(connectionFactory, courseId);
        if (course is null || course.IsDeleted || course.TeacherSpaceId != discount.TeacherSpaceId)
        {
            throw new InvalidOperationException("The discount does not belong to this course's TeacherSpace.");
        }

        if (DiscountCourse.GetById(connectionFactory, discountId, courseId) is null)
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

    public List<Discount> GetBySpace(DatabaseConnectionFactory connectionFactory, long teacherSpaceId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return Discount.GetAll(connectionFactory)
            .Where(discount => discount.TeacherSpaceId == teacherSpaceId)
            .ToList();
    }

    private static void Validate(Discount discount)
    {
        if (string.IsNullOrWhiteSpace(discount.Name) || discount.Name.Length > 150)
        {
            throw new ArgumentException("Discount name is required and must be 150 characters or fewer.");
        }

        if (!DiscountTypes.Contains(discount.DiscountType))
        {
            throw new ArgumentException("Discount type must be Fixed or Percentage.");
        }

        if (discount.DiscountValue < 0)
        {
            throw new ArgumentException("Discount value cannot be negative.");
        }

        if (discount.DiscountType == "Percentage" && discount.DiscountValue > 100)
        {
            throw new ArgumentException("Percentage discount cannot exceed 100.");
        }

        if (discount.ExpiresAt is not null && discount.StartsAt >= discount.ExpiresAt)
        {
            throw new ArgumentException("Discount start time must be before its expiration time.");
        }
    }
}
