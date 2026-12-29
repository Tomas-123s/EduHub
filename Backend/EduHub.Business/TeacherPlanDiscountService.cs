using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Applies and manages discount offers for teacher subscription plans.
/// </summary>
public class TeacherPlanDiscountService
{
    private static readonly string[] DiscountTypes = { "Fixed", "Percentage" };
    private static readonly string[] UsageModes = { "PerTeacherUses", "DateRange" };

    public async Task<List<TeacherPlanDiscount>> GetByPlanAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherPlanId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await TeacherPlanDiscount.GetByPlanIdAsync(connectionFactory, teacherPlanId, cancellationToken);
    }

    public async Task<long> CreateAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherPlanId,
        string name,
        string discountType,
        decimal discountValue,
        string usageMode,
        int? maxUsesPerTeacher,
        DateTime? startsAt,
        DateTime? expiresAt,
        bool isActive = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (await TeacherPlan.GetByIdAsync(connectionFactory, teacherPlanId, cancellationToken) is null)
        {
            throw new InvalidOperationException("The teacher plan does not exist.");
        }

        TeacherPlanDiscount discount = new TeacherPlanDiscount
        {
            TeacherPlanId = teacherPlanId,
            Name = InputValidator.RequireText(name, nameof(name), 150),
            DiscountType = InputValidator.RequireChoice(discountType, DiscountTypes, nameof(discountType)),
            DiscountValue = discountValue,
            UsageMode = InputValidator.RequireChoice(usageMode, UsageModes, nameof(usageMode)),
            MaxUsesPerTeacher = maxUsesPerTeacher,
            StartsAt = startsAt?.ToUniversalTime(),
            ExpiresAt = expiresAt?.ToUniversalTime(),
            IsActive = isActive
        };

        Validate(discount);
        return await TeacherPlanDiscount.InsertAsync(connectionFactory, discount, cancellationToken);
    }

    public async Task<bool> UpdateAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherPlanDiscountId,
        string name,
        string discountType,
        decimal discountValue,
        string usageMode,
        int? maxUsesPerTeacher,
        DateTime? startsAt,
        DateTime? expiresAt,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherPlanDiscount? discount = await TeacherPlanDiscount.GetByIdAsync(
            connectionFactory,
            teacherPlanDiscountId,
            cancellationToken);
        if (discount is null)
        {
            return false;
        }

        discount.Name = InputValidator.RequireText(name, nameof(name), 150);
        discount.DiscountType = InputValidator.RequireChoice(discountType, DiscountTypes, nameof(discountType));
        discount.DiscountValue = discountValue;
        discount.UsageMode = InputValidator.RequireChoice(usageMode, UsageModes, nameof(usageMode));
        discount.MaxUsesPerTeacher = maxUsesPerTeacher;
        discount.StartsAt = startsAt?.ToUniversalTime();
        discount.ExpiresAt = expiresAt?.ToUniversalTime();
        discount.IsActive = isActive;

        Validate(discount);
        return await TeacherPlanDiscount.UpdateAsync(connectionFactory, discount, cancellationToken);
    }

    public async Task<(TeacherPlanDiscount Discount, decimal DiscountAmount)> ValidateAndCalculateAsync(
        DatabaseTransaction transaction,
        long teacherPlanDiscountId,
        long teacherPlanId,
        long teacherSpaceId,
        decimal originalPrice,
        DateTime atUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        if (originalPrice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(originalPrice), "Original plan price cannot be negative.");
        }

        TeacherPlanDiscount? discount = await TeacherPlanDiscount.GetByIdAsync(
            transaction,
            teacherPlanDiscountId,
            cancellationToken);
        if (discount is null || !discount.IsActive || discount.TeacherPlanId != teacherPlanId)
        {
            throw new InvalidOperationException("The discount is inactive or does not belong to this plan.");
        }

        DateTime now = atUtc.ToUniversalTime();
        if (discount.UsageMode == "DateRange")
        {
            if (discount.StartsAt is null || discount.ExpiresAt is null ||
                now < discount.StartsAt.Value || now >= discount.ExpiresAt.Value)
            {
                throw new InvalidOperationException("The discount is outside its active date range.");
            }
        }
        else
        {
            int uses = await TeacherPlanDiscount.CountUsesForTeacherAsync(
                transaction,
                discount.TeacherPlanDiscountId,
                teacherSpaceId,
                cancellationToken);
            if (discount.MaxUsesPerTeacher is null || uses >= discount.MaxUsesPerTeacher.Value)
            {
                throw new InvalidOperationException("The teacher has reached the use limit for this discount.");
            }
        }

        decimal amount = discount.DiscountType == "Percentage"
            ? decimal.Round(originalPrice * discount.DiscountValue / 100m, 2, MidpointRounding.AwayFromZero)
            : discount.DiscountValue;

        return (discount, Math.Min(originalPrice, amount));
    }

    private static void Validate(TeacherPlanDiscount discount)
    {
        InputValidator.RequireNonNegative(discount.DiscountValue, nameof(discount.DiscountValue));
        if (discount.DiscountType == "Percentage" && discount.DiscountValue > 100)
        {
            throw new ArgumentException("Percentage discount cannot exceed 100%.", nameof(discount.DiscountValue));
        }

        if (discount.UsageMode == "PerTeacherUses")
        {
            if (discount.MaxUsesPerTeacher is null or <= 0 ||
                discount.StartsAt is not null || discount.ExpiresAt is not null)
            {
                throw new ArgumentException(
                    "PerTeacherUses requires a positive use limit and no date range.",
                    nameof(discount));
            }
        }
        else if (discount.UsageMode == "DateRange")
        {
            if (discount.MaxUsesPerTeacher is not null ||
                discount.StartsAt is null || discount.ExpiresAt is null ||
                discount.StartsAt >= discount.ExpiresAt)
            {
                throw new ArgumentException(
                    "DateRange requires a start and end time, no per-teacher use limit, and start before end.",
                    nameof(discount));
            }
        }
    }
}
