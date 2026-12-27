using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Implements the scheduled seven-day receipt image cleanup rule across all four
/// proof types. Only the image bytes are removed; payment, receipt, and review
/// metadata stay in place. Safe to run repeatedly.
/// </summary>
public class ReceiptImageCleanupService
{
    /// <summary>
    /// Deletes image bytes whose retention deadline has passed and records ImageDeletedAt.
    /// Returns the number of receipt rows cleaned.
    /// </summary>
    public int CleanupDueImages(DatabaseConnectionFactory connectionFactory, DateTime? atUtc = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        DateTime now = (atUtc ?? DateTime.UtcNow).ToUniversalTime();
        int cleaned = 0;

        foreach (CoursePaymentReceipt receipt in CoursePaymentReceipt.GetAll(connectionFactory))
        {
            if (!IsDue(receipt.ImageData, receipt.ImageDeleteAfter, receipt.ImageDeletedAt, now))
            {
                continue;
            }

            receipt.ImageData = null;
            receipt.ImageDeletedAt = now;
            if (CoursePaymentReceipt.Update(connectionFactory, receipt))
            {
                cleaned++;
            }
        }

        foreach (TeacherSubscriptionPaymentReceipt receipt in TeacherSubscriptionPaymentReceipt.GetAll(connectionFactory))
        {
            if (!IsDue(receipt.ImageData, receipt.ImageDeleteAfter, receipt.ImageDeletedAt, now))
            {
                continue;
            }

            receipt.ImageData = null;
            receipt.ImageDeletedAt = now;
            if (TeacherSubscriptionPaymentReceipt.Update(connectionFactory, receipt))
            {
                cleaned++;
            }
        }

        foreach (PreservationReceiptSubmission receipt in PreservationReceiptSubmission.GetAll(connectionFactory))
        {
            if (!IsDue(receipt.ImageData, receipt.ImageDeleteAfter, receipt.ImageDeletedAt, now))
            {
                continue;
            }

            receipt.ImageData = null;
            receipt.ImageDeletedAt = now;
            if (PreservationReceiptSubmission.Update(connectionFactory, receipt))
            {
                cleaned++;
            }
        }

        foreach (MonthlyCommissionSettlementReceipt receipt in MonthlyCommissionSettlementReceipt.GetAll(connectionFactory))
        {
            if (!IsDue(receipt.ImageData, receipt.ImageDeleteAfter, receipt.ImageDeletedAt, now))
            {
                continue;
            }

            receipt.ImageData = null;
            receipt.ImageDeletedAt = now;
            if (MonthlyCommissionSettlementReceipt.Update(connectionFactory, receipt))
            {
                cleaned++;
            }
        }

        return cleaned;
    }

    private static bool IsDue(
        byte[]? imageData,
        DateTime? imageDeleteAfter,
        DateTime? imageDeletedAt,
        DateTime nowUtc)
    {
        return imageData is not null &&
               imageDeletedAt is null &&
               imageDeleteAfter is not null &&
               imageDeleteAfter <= nowUtc;
    }
}
