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
    public async Task<int> CleanupDueImagesAsync(DatabaseConnectionFactory connectionFactory, DateTime? atUtc = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        DateTime now = (atUtc ?? DateTime.UtcNow).ToUniversalTime();
        int cleaned = 0;

        foreach (CoursePaymentReceipt receipt in await CoursePaymentReceipt.GetDueForImageCleanupAsync(
                     connectionFactory, now, cancellationToken: cancellationToken))
        {
            receipt.ImageData = null;
            receipt.ImageDeletedAt = now;
            if (await CoursePaymentReceipt.UpdateAsync(connectionFactory, receipt, cancellationToken: cancellationToken))
            {
                cleaned++;
            }
        }

        foreach (TeacherSubscriptionPaymentReceipt receipt in await TeacherSubscriptionPaymentReceipt.GetDueForImageCleanupAsync(
                     connectionFactory, now, cancellationToken: cancellationToken))
        {
            receipt.ImageData = null;
            receipt.ImageDeletedAt = now;
            if (await TeacherSubscriptionPaymentReceipt.UpdateAsync(connectionFactory, receipt, cancellationToken: cancellationToken))
            {
                cleaned++;
            }
        }

        foreach (PreservationReceiptSubmission receipt in await PreservationReceiptSubmission.GetDueForImageCleanupAsync(
                     connectionFactory, now, cancellationToken: cancellationToken))
        {
            receipt.ImageData = null;
            receipt.ImageDeletedAt = now;
            if (await PreservationReceiptSubmission.UpdateAsync(connectionFactory, receipt, cancellationToken: cancellationToken))
            {
                cleaned++;
            }
        }

        foreach (MonthlyCommissionSettlementReceipt receipt in await MonthlyCommissionSettlementReceipt.GetDueForImageCleanupAsync(
                     connectionFactory, now, cancellationToken: cancellationToken))
        {
            receipt.ImageData = null;
            receipt.ImageDeletedAt = now;
            if (await MonthlyCommissionSettlementReceipt.UpdateAsync(connectionFactory, receipt, cancellationToken: cancellationToken))
            {
                cleaned++;
            }
        }

        return cleaned;
    }
}
