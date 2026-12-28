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

    public async Task<long> CreateSettlementAsync(
        DatabaseConnectionFactory connectionFactory,
        long monthlyCommissionStatementId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        MonthlyCommissionStatement? statement =
            await MonthlyCommissionStatement.GetByIdAsync(connectionFactory, monthlyCommissionStatementId, cancellationToken: cancellationToken);
        if (statement is null)
        {
            throw new InvalidOperationException("The commission statement does not exist.");
        }

        if (statement.Status == "Confirmed" || statement.Status == "Waived")
        {
            throw new InvalidOperationException("This statement cannot create a settlement.");
        }

        MonthlyCommissionSettlement? existing = await MonthlyCommissionSettlement.GetByStatementIdAsync(
            connectionFactory,
            monthlyCommissionStatementId,
            cancellationToken: cancellationToken);
        if (existing is not null)
        {
            throw new InvalidOperationException("This statement already has a settlement record.");
        }

        try
        {
            return await MonthlyCommissionSettlement.InsertAsync(
                connectionFactory,
                new MonthlyCommissionSettlement
                {
                    MonthlyCommissionStatementId = monthlyCommissionStatementId,
                    AmountSnapshot = statement.TotalAmountDue,
                    Status = "Pending"
                }, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException("This statement already has a settlement record.", exception);
        }
    }

    public async Task<long> SubmitReceiptAsync(
        DatabaseConnectionFactory connectionFactory,
        long settlementId,
        byte[] imageData,
        string imageContentType,
        string originalFileName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        ProcessedReceiptImage processedImage = ReceiptImageProcessor.Process(imageData, imageContentType, originalFileName);

        MonthlyCommissionSettlement? settlement =
            await MonthlyCommissionSettlement.GetByIdAsync(connectionFactory, settlementId, cancellationToken: cancellationToken);
        if (settlement is null || settlement.Status != "Pending")
        {
            throw new InvalidOperationException("Proofs can only be submitted for a Pending settlement.");
        }

        MonthlyCommissionSettlementReceipt? pendingReceipt =
            await MonthlyCommissionSettlementReceipt.GetPendingBySettlementIdAsync(
                connectionFactory,
                settlementId,
                cancellationToken: cancellationToken);
        if (pendingReceipt is not null)
        {
            throw new InvalidOperationException("A receipt is already waiting for review.");
        }

        try
        {
            return await MonthlyCommissionSettlementReceipt.InsertAsync(
                connectionFactory,
                new MonthlyCommissionSettlementReceipt
                {
                    MonthlyCommissionSettlementId = settlementId,
                    ImageData = processedImage.ImageData,
                    ImageContentType = processedImage.ImageContentType,
                    OriginalFileName = processedImage.OriginalFileName,
                    Status = "Pending"
                }, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException("A receipt is already waiting for review.", exception);
        }
    }

    /// <summary>
    /// Reviews a settlement proof. Acceptance confirms the settlement and its statement.
    /// </summary>
    public async Task<bool> ReviewReceiptAsync(
        DatabaseConnectionFactory connectionFactory,
        long receiptId,
        long reviewerPersonId,
        bool accept,
        string? reviewNotes = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (!await _authorizationService.IsPlatformAdminAsync(connectionFactory, reviewerPersonId, cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only PlatformAdmin can review commission receipts.");
        }

        MonthlyCommissionSettlementReceipt? receipt =
            await MonthlyCommissionSettlementReceipt.GetByIdAsync(connectionFactory, receiptId, cancellationToken: cancellationToken);
        if (receipt is null)
        {
            return false;
        }

        if (receipt.Status != "Pending")
        {
            throw new InvalidOperationException("Only a Pending receipt can be reviewed.");
        }

        Person? reviewer = await Person.GetByIdAsync(connectionFactory, reviewerPersonId, cancellationToken: cancellationToken);
        if (reviewer is null)
        {
            throw new InvalidOperationException("The reviewer does not exist.");
        }

        string? cleanNotes = InputValidator.OptionalText(reviewNotes, nameof(reviewNotes), 1000);

        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
        MonthlyCommissionSettlementReceipt? currentReceipt =
            await MonthlyCommissionSettlementReceipt.GetByIdAsync(transaction, receiptId, cancellationToken: cancellationToken);
        if (currentReceipt is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        if (currentReceipt.Status != "Pending")
        {
            throw new InvalidOperationException("Only a Pending receipt can be reviewed.");
        }

        DateTime reviewedAt = DateTime.UtcNow;
        currentReceipt.Status = accept ? "Accepted" : "Rejected";
        currentReceipt.ReviewedByPersonId = reviewerPersonId;
        currentReceipt.ReviewerNameSnapshot = reviewer.FullName;
        currentReceipt.ReviewedAt = reviewedAt;
        currentReceipt.ReviewNotes = cleanNotes;
        currentReceipt.ImageDeleteAfter = reviewedAt.AddDays(7);
        await MonthlyCommissionSettlementReceipt.UpdateAsync(transaction, currentReceipt, cancellationToken: cancellationToken);

        if (accept)
        {
            MonthlyCommissionSettlement? settlement =
                await MonthlyCommissionSettlement.GetByIdAsync(transaction, currentReceipt.MonthlyCommissionSettlementId, cancellationToken: cancellationToken);
            if (settlement is not null && settlement.Status == "Pending")
            {
                settlement.Status = "Confirmed";
                settlement.ConfirmedAt = reviewedAt;
                await MonthlyCommissionSettlement.UpdateAsync(transaction, settlement, cancellationToken: cancellationToken);

                MonthlyCommissionStatement? statement =
                    await MonthlyCommissionStatement.GetByIdAsync(transaction, settlement.MonthlyCommissionStatementId, cancellationToken: cancellationToken);
                if (statement is not null && statement.Status != "Waived")
                {
                    statement.Status = "Confirmed";
                    await MonthlyCommissionStatement.UpdateAsync(transaction, statement, cancellationToken: cancellationToken);
                }
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<List<MonthlyCommissionSettlementReceipt>> GetReceiptsAsync(
        DatabaseConnectionFactory connectionFactory,
        long settlementId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await MonthlyCommissionSettlementReceipt.GetBySettlementIdAsync(
            connectionFactory,
            settlementId,
            cancellationToken: cancellationToken);
    }
}
