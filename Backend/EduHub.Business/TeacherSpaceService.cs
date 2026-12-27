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
    public long Create(
        DatabaseConnectionFactory connectionFactory,
        long ownerPersonId,
        string name)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanName = name?.Trim() ?? string.Empty;
        if (cleanName.Length == 0 || cleanName.Length > 200)
        {
            throw new ArgumentException("TeacherSpace name is required and must be 200 characters or fewer.", nameof(name));
        }

        if (TeacherProfile.GetById(connectionFactory, ownerPersonId) is null)
        {
            throw new InvalidOperationException("The owner must have a TeacherProfile.");
        }

        UserAccount? account = UserAccount.GetByPersonId(connectionFactory, ownerPersonId);
        if (account is null || account.AccountType != "Teacher" || account.AccountStatus != "Active")
        {
            throw new InvalidOperationException("The owner must have an Active Teacher account.");
        }

        bool alreadyHasSpace = TeacherSpace.GetAll(connectionFactory)
            .Any(space => space.OwnerPersonId == ownerPersonId);
        if (alreadyHasSpace)
        {
            throw new InvalidOperationException("Each teacher can own only one TeacherSpace.");
        }

        TeacherSpace space = new TeacherSpace
        {
            OwnerPersonId = ownerPersonId,
            Name = cleanName,
            Status = "Active"
        };

        return TeacherSpace.Insert(connectionFactory, space);
    }

    public TeacherSpace? GetById(DatabaseConnectionFactory connectionFactory, long teacherSpaceId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return TeacherSpace.GetById(connectionFactory, teacherSpaceId);
    }

    public TeacherSpace? GetByOwner(DatabaseConnectionFactory connectionFactory, long ownerPersonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return TeacherSpace.GetAll(connectionFactory)
            .FirstOrDefault(space => space.OwnerPersonId == ownerPersonId);
    }

    public List<TeacherSpace> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return TeacherSpace.GetAll(connectionFactory);
    }

    /// <summary>
    /// Renames a TeacherSpace that is not deleted.
    /// </summary>
    public bool UpdateName(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string name)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanName = name?.Trim() ?? string.Empty;
        if (cleanName.Length == 0 || cleanName.Length > 200)
        {
            throw new ArgumentException("TeacherSpace name is required and must be 200 characters or fewer.", nameof(name));
        }

        TeacherSpace? space = TeacherSpace.GetById(connectionFactory, teacherSpaceId);
        if (space is null)
        {
            return false;
        }

        if (space.Status == "Deleted")
        {
            throw new InvalidOperationException("A deleted TeacherSpace cannot be renamed.");
        }

        space.Name = cleanName;
        return TeacherSpace.Update(connectionFactory, space);
    }
}
