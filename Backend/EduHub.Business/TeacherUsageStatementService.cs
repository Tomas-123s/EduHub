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
}
