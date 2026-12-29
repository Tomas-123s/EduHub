using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>Generates monthly snapshots and lists a teacher's video usage statements.</summary>
public class TeacherUsageStatementService
{
    private readonly AuthorizationService _authorizationService;

    public TeacherUsageStatementService(AuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        _authorizationService = authorizationService;
    }

    public async Task<long> GenerateAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        short year,
        byte month,
        long actorPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        if (!await _authorizationService.IsPlatformAdminAsync(
                connectionFactory, actorPersonId, cancellationToken: cancellationToken))
            throw new UnauthorizedAccessException("Only PlatformAdmin can generate usage statements.");

        TeacherSpace space = await TeacherSpace.GetByIdAsync(
            connectionFactory, teacherSpaceId, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("TeacherSpace was not found.");
        Person teacher = await Person.GetByIdAsync(
            connectionFactory, space.OwnerPersonId, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Teacher account was not found.");

        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
        long statementId = await TeacherUsageStatement.GenerateAsync(
            transaction, space, teacher, year, month, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return statementId;
    }

    public Task<List<TeacherUsageStatement>> GetForSpaceAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return TeacherUsageStatement.GetByTeacherSpaceAsync(connectionFactory, teacherSpaceId, cancellationToken);
    }

    public async Task<(long PaymentId, decimal Amount, TeacherUsageStatement Statement)> BeginPaymentAsync(
        DatabaseConnectionFactory connectionFactory,
        long statementId,
        long actorPersonId,
        CancellationToken cancellationToken = default)
    {
        TeacherUsageStatement statement = await TeacherUsageStatement.GetByIdAsync(
            connectionFactory, statementId, cancellationToken)
            ?? throw new InvalidOperationException("Usage statement was not found.");
        bool isAdmin = await _authorizationService.IsPlatformAdminAsync(connectionFactory, actorPersonId, cancellationToken);
        bool isOwner = await _authorizationService.IsSpaceOwnerAsync(
            connectionFactory, statement.TeacherSpaceIdSnapshot, actorPersonId, cancellationToken);
        if (!isAdmin && !isOwner) throw new UnauthorizedAccessException("Only the TeacherSpace owner can pay this usage statement.");

        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
        (long paymentId, decimal amount) = await TeacherUsageStatementPayment.CreatePendingAsync(
            transaction, statementId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (paymentId, amount, statement);
    }

    public async Task ConfirmGatewayPaymentAsync(
        DatabaseConnectionFactory connectionFactory,
        long statementId,
        string provider,
        string providerTransactionId,
        decimal amountPaid,
        CancellationToken cancellationToken = default)
    {
        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
        await TeacherUsageStatementPayment.ConfirmAsync(
            transaction, statementId, provider, providerTransactionId, amountPaid, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
