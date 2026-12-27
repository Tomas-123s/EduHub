using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages monthly commission settlement records, proof submission, and PlatformAdmin review.
/// </summary>
public class CommissionSettlementService
{
    private readonly AuthorizationService _authorizationService;

    public CommissionSettlementService(AuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        _authorizationService = authorizationService;
    }

    public long CreateSettlement(
        DatabaseConnectionFactory connectionFactory,
        long monthlyCommissionStatementId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        MonthlyCommissionStatement? statement =
            MonthlyCommissionStatement.GetById(connectionFactory, monthlyCommissionStatementId);
        if (statement is null)
        {
            throw new InvalidOperationException("The commission statement does not exist.");
        }

        if (statement.Status == "Confirmed" || statement.Status == "Waived")
        {
            throw new InvalidOperationException("This statement cannot create a settlement.");
        }

        bool exists = MonthlyCommissionSettlement.GetAll(connectionFactory)
            .Any(item => item.MonthlyCommissionStatementId == monthlyCommissionStatementId);
        if (exists)
        {
            throw new InvalidOperationException("This statement already has a settlement record.");
        }

        return MonthlyCommissionSettlement.Insert(
            connectionFactory,
            new MonthlyCommissionSettlement
            {
                MonthlyCommissionStatementId = monthlyCommissionStatementId,
                AmountSnapshot = statement.TotalAmountDue,
                Status = "Pending"
            });
    }

    public long SubmitReceipt(
        DatabaseConnectionFactory connectionFactory,
        long settlementId,
        byte[] imageData,
        string imageContentType,
        string originalFileName)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (imageData is null || imageData.Length == 0)
        {
            throw new ArgumentException("Receipt image is required.", nameof(imageData));
        }

        MonthlyCommissionSettlement? settlement =
            MonthlyCommissionSettlement.GetById(connectionFactory, settlementId);
        if (settlement is null || settlement.Status != "Pending")
        {
            throw new InvalidOperationException("Proofs can only be submitted for a Pending settlement.");
        }

        bool pendingExists = MonthlyCommissionSettlementReceipt.GetAll(connectionFactory)
            .Any(receipt => receipt.MonthlyCommissionSettlementId == settlementId && receipt.Status == "Pending");
        if (pendingExists)
        {
            throw new InvalidOperationException("A receipt is already waiting for review.");
        }

        ValidateReceiptMetadata(imageContentType, originalFileName);

        return MonthlyCommissionSettlementReceipt.Insert(
            connectionFactory,
            new MonthlyCommissionSettlementReceipt
            {
                MonthlyCommissionSettlementId = settlementId,
                ImageData = imageData,
                ImageContentType = imageContentType.Trim(),
                OriginalFileName = originalFileName.Trim(),
                Status = "Pending"
            });
    }

    /// <summary>
    /// Reviews a settlement proof. Acceptance confirms the settlement and its statement.
    /// </summary>
    public bool ReviewReceipt(
        DatabaseConnectionFactory connectionFactory,
        long receiptId,
        long reviewerPersonId,
        bool accept,
        string? reviewNotes = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (!_authorizationService.IsPlatformAdmin(connectionFactory, reviewerPersonId))
        {
            throw new UnauthorizedAccessException("Only PlatformAdmin can review commission receipts.");
        }

        MonthlyCommissionSettlementReceipt? receipt =
            MonthlyCommissionSettlementReceipt.GetById(connectionFactory, receiptId);
        if (receipt is null)
        {
            return false;
        }

        if (receipt.Status != "Pending")
        {
            throw new InvalidOperationException("Only a Pending receipt can be reviewed.");
        }

        Person? reviewer = Person.GetById(connectionFactory, reviewerPersonId);
        if (reviewer is null)
        {
            throw new InvalidOperationException("The reviewer does not exist.");
        }

        if (reviewNotes is not null && reviewNotes.Length > 1000)
        {
            throw new ArgumentException("Review notes must be 1000 characters or fewer.", nameof(reviewNotes));
        }

        DateTime reviewedAt = DateTime.UtcNow;
        string? cleanNotes = string.IsNullOrWhiteSpace(reviewNotes) ? null : reviewNotes.Trim();

        receipt.Status = accept ? "Accepted" : "Rejected";
        receipt.ReviewedByPersonId = reviewerPersonId;
        receipt.ReviewerNameSnapshot = reviewer.FullName;
        receipt.ReviewedAt = reviewedAt;
        receipt.ReviewNotes = cleanNotes;
        receipt.ImageDeleteAfter = reviewedAt.AddDays(7);
        MonthlyCommissionSettlementReceipt.Update(connectionFactory, receipt);

        if (accept)
        {
            MonthlyCommissionSettlement? settlement =
                MonthlyCommissionSettlement.GetById(connectionFactory, receipt.MonthlyCommissionSettlementId);
            if (settlement is not null && settlement.Status == "Pending")
            {
                settlement.Status = "Confirmed";
                settlement.ConfirmedAt = reviewedAt;
                MonthlyCommissionSettlement.Update(connectionFactory, settlement);

                MonthlyCommissionStatement? statement =
                    MonthlyCommissionStatement.GetById(connectionFactory, settlement.MonthlyCommissionStatementId);
                if (statement is not null && statement.Status != "Waived")
                {
                    statement.Status = "Confirmed";
                    MonthlyCommissionStatement.Update(connectionFactory, statement);
                }
            }
        }

        return true;
    }

    public List<MonthlyCommissionSettlementReceipt> GetReceipts(
        DatabaseConnectionFactory connectionFactory,
        long settlementId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return MonthlyCommissionSettlementReceipt.GetAll(connectionFactory)
            .Where(receipt => receipt.MonthlyCommissionSettlementId == settlementId)
            .OrderByDescending(receipt => receipt.SubmittedAt)
            .ToList();
    }

    private static void ValidateReceiptMetadata(string imageContentType, string originalFileName)
    {
        if (string.IsNullOrWhiteSpace(imageContentType) || imageContentType.Trim().Length > 100)
        {
            throw new ArgumentException("Image content type is required and must be 100 characters or fewer.", nameof(imageContentType));
        }

        if (string.IsNullOrWhiteSpace(originalFileName) || originalFileName.Trim().Length > 255)
        {
            throw new ArgumentException("Original file name is required and must be 255 characters or fewer.", nameof(originalFileName));
        }
    }
}
