using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Creates and maintains the basic TeacherSpace record.
/// Blocking-driven status changes are handled by SpaceBlockingService.
/// </summary>
public class TeacherSpaceService
{
    /// <summary>
    /// Creates the single TeacherSpace owned by a teacher.
    /// </summary>
    public async Task<long> CreateAsync(
        DatabaseConnectionFactory connectionFactory,
        long ownerPersonId,
        string name,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanName = InputValidator.RequireText(name, nameof(name), 200);

        if (await TeacherProfile.GetByIdAsync(connectionFactory, ownerPersonId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("The owner must have a TeacherProfile.");
        }

        UserAccount? account = await UserAccount.GetByPersonIdAsync(connectionFactory, ownerPersonId, cancellationToken: cancellationToken);
        if (account is null || account.AccountType != "Teacher" || account.AccountStatus != "Active")
        {
            throw new InvalidOperationException("The owner must have an Active Teacher account.");
        }

        TeacherSpace? existing = await TeacherSpace.GetByOwnerPersonIdAsync(
            connectionFactory,
            ownerPersonId,
            cancellationToken: cancellationToken);
        if (existing is not null)
        {
            throw new InvalidOperationException("Each teacher can own only one TeacherSpace.");
        }

        TeacherSpace space = new TeacherSpace
        {
            OwnerPersonId = ownerPersonId,
            Name = cleanName,
            Status = "Active"
        };

        try
        {
            return await TeacherSpace.InsertAsync(connectionFactory, space, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException("Each teacher can own only one TeacherSpace.", exception);
        }
    }

    public async Task<TeacherSpace?> GetByIdAsync(DatabaseConnectionFactory connectionFactory, long teacherSpaceId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await TeacherSpace.GetByIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken);
    }

    public async Task<TeacherSpace?> GetByOwnerAsync(DatabaseConnectionFactory connectionFactory, long ownerPersonId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await TeacherSpace.GetByOwnerPersonIdAsync(connectionFactory, ownerPersonId, cancellationToken: cancellationToken);
    }

    public async Task<List<TeacherSpaceSummary>> BrowseActiveAsync(
        DatabaseConnectionFactory connectionFactory,
        string? search,
        string? subject = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await TeacherSpace.BrowseActiveAsync(connectionFactory, search, subject, cancellationToken);
    }

    public async Task<List<TeacherSpaceSummary>> GetJoinedByStudentAsync(
        DatabaseConnectionFactory connectionFactory,
        long studentPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await TeacherSpace.GetJoinedByStudentAsync(connectionFactory, studentPersonId, cancellationToken);
    }

    public async Task<TeacherSpaceAdminOverview?> GetAdminOverviewAsync(DatabaseConnectionFactory connectionFactory, long teacherSpaceId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await TeacherSpaceAdminOverview.GetAsync(connectionFactory, teacherSpaceId, cancellationToken);
    }

    public async Task<bool> UpdateTeacherImageAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        byte[] imageData,
        string imageContentType,
        string originalFileName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        ProcessedReceiptImage processed = ReceiptImageProcessor.Process(
            imageData,
            imageContentType,
            originalFileName);

        return await TeacherSpace.UpdateTeacherImageAsync(
            connectionFactory,
            teacherSpaceId,
            processed.ImageData,
            processed.ImageContentType,
            cancellationToken);
    }

    public async Task<(byte[] Data, string ContentType)?> GetTeacherImageAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await TeacherSpace.GetTeacherImageAsync(connectionFactory, teacherSpaceId, cancellationToken);
    }

    public async Task<List<TeacherSpace>> GetAllAsync(DatabaseConnectionFactory connectionFactory, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await TeacherSpace.GetAllAsync(connectionFactory, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Returns one page of TeacherSpaces.
    /// </summary>
    public async Task<PagedResult<TeacherSpace>> GetPageAsync(
        DatabaseConnectionFactory connectionFactory,
        int pageNumber,
        int pageSize,
        string? search,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        (int offset, int validatedPageSize) = InputValidator.ValidatePage(pageNumber, pageSize);
        (List<TeacherSpace> items, int totalCount) = await TeacherSpace.GetPageAsync(
            connectionFactory,
            offset,
            validatedPageSize,
            search,
            cancellationToken);

        return new PagedResult<TeacherSpace>(items, pageNumber, validatedPageSize, totalCount);
    }

    /// <summary>
    /// Renames a TeacherSpace that is not deleted.
    /// </summary>
    public async Task<bool> UpdateNameAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string name,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanName = InputValidator.RequireText(name, nameof(name), 200);

        TeacherSpace? space = await TeacherSpace.GetByIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken);
        if (space is null)
        {
            return false;
        }

        if (space.Status == "Deleted")
        {
            throw new InvalidOperationException("A deleted TeacherSpace cannot be renamed.");
        }

        space.Name = cleanName;
        return await TeacherSpace.UpdateAsync(connectionFactory, space, cancellationToken: cancellationToken);
    }

    public async Task<bool> UpdateDescriptionAsync(DatabaseConnectionFactory connectionFactory, long teacherSpaceId, string? description, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        string? cleanDescription = string.IsNullOrWhiteSpace(description) ? null : InputValidator.RequireText(description, nameof(description), 2000);
        return await TeacherSpace.UpdateDescriptionAsync(connectionFactory, teacherSpaceId, cleanDescription, cancellationToken);
    }

    public async Task<byte?> GetStudentRatingAsync(DatabaseConnectionFactory connectionFactory, long teacherSpaceId, long studentPersonId, CancellationToken cancellationToken = default)
    {
        await EnsureRatingEligibleAsync(connectionFactory, teacherSpaceId, studentPersonId, cancellationToken);
        return await TeacherSpaceRating.GetAsync(connectionFactory, teacherSpaceId, studentPersonId, cancellationToken);
    }

    public async Task RateAsync(DatabaseConnectionFactory connectionFactory, long teacherSpaceId, long studentPersonId, byte rating, CancellationToken cancellationToken = default)
    {
        if (rating is < 1 or > 5) throw new ArgumentOutOfRangeException(nameof(rating), "Rating must be from 1 to 5.");
        await EnsureRatingEligibleAsync(connectionFactory, teacherSpaceId, studentPersonId, cancellationToken);
        await TeacherSpaceRating.SaveAsync(connectionFactory, teacherSpaceId, studentPersonId, rating, cancellationToken);
    }

    private static async Task EnsureRatingEligibleAsync(DatabaseConnectionFactory connectionFactory, long teacherSpaceId, long studentPersonId, CancellationToken cancellationToken)
    {
        UserAccount? account = await UserAccount.GetByPersonIdAsync(connectionFactory, studentPersonId, cancellationToken: cancellationToken);
        if (account is null || account.AccountType != "Student" || account.AccountStatus != "Active")
            throw new UnauthorizedAccessException("Only active students can rate a TeacherSpace.");
        if (await SpaceMember.GetActiveByTeacherSpaceAndPersonIdAsync(connectionFactory, teacherSpaceId, studentPersonId, cancellationToken) is null)
            throw new UnauthorizedAccessException("An active membership is required to rate this TeacherSpace.");
        TeacherSpace? space = await TeacherSpace.GetByIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken);
        if (space is null || space.Status != "Active") throw new InvalidOperationException("TeacherSpace is unavailable.");
    }
}
