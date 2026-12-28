using EduHub.Business;
using EduHub.Data;

namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// Shared server-side authorization checks for controllers.
/// </summary>
public class ApiAccessHelper
{
    private readonly AuthorizationService _authorizationService;

    public ApiAccessHelper(AuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        _authorizationService = authorizationService;
    }

    public async Task EnsurePlatformAdminAsync(
        DatabaseConnectionFactory connectionFactory,
        long personId,
        CancellationToken cancellationToken)
    {
        if (!await _authorizationService.IsPlatformAdminAsync(connectionFactory, personId, cancellationToken))
        {
            throw new UnauthorizedAccessException("PlatformAdmin access is required.");
        }
    }

    public async Task EnsureSpaceOwnerAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long personId,
        CancellationToken cancellationToken)
    {
        if (!await _authorizationService.IsSpaceOwnerAsync(connectionFactory, teacherSpaceId, personId, cancellationToken))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can perform this action.");
        }
    }

    public async Task EnsureSpaceOwnerOrAdminAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long personId,
        CancellationToken cancellationToken)
    {
        if (await _authorizationService.IsPlatformAdminAsync(connectionFactory, personId, cancellationToken))
        {
            return;
        }

        if (!await _authorizationService.IsSpaceOwnerAsync(connectionFactory, teacherSpaceId, personId, cancellationToken))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner or PlatformAdmin can perform this action.");
        }
    }
}
