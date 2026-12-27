using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages TeacherSpace memberships and individual member permission overrides.
/// Old membership rows are ended, never reactivated or erased.
/// </summary>
public class SpaceMembershipService
{
    /// <summary>
    /// Adds a new Active membership for a Student or Assistant account.
    /// </summary>
    public long AddMember(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long personId,
        long roleId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSpace? space = TeacherSpace.GetById(connectionFactory, teacherSpaceId);
        if (space is null || space.Status != "Active")
        {
            throw new InvalidOperationException("Members can only be added to an Active TeacherSpace.");
        }

        Role? role = Role.GetById(connectionFactory, roleId);
        if (role is null || !role.IsActive || role.Scope != "TeacherSpace")
        {
            throw new InvalidOperationException("Membership requires an active TeacherSpace role.");
        }

        UserAccount? account = UserAccount.GetByPersonId(connectionFactory, personId);
        if (account is null || account.AccountStatus != "Active")
        {
            throw new InvalidOperationException("The member must have an Active account.");
        }

        if (account.AccountType == "Student")
        {
            if (StudentProfile.GetById(connectionFactory, personId) is null)
            {
                throw new InvalidOperationException("The student profile is missing.");
            }
        }
        else if (account.AccountType == "Assistant")
        {
            if (AssistantProfile.GetById(connectionFactory, personId) is null)
            {
                throw new InvalidOperationException("The assistant profile is missing.");
            }
        }
        else
        {
            throw new InvalidOperationException("Only Student and Assistant accounts can be space members.");
        }

        bool hasActiveMembership = SpaceMember.GetAll(connectionFactory).Any(member =>
            member.TeacherSpaceId == teacherSpaceId &&
            member.PersonId == personId &&
            member.Status == "Active");
        if (hasActiveMembership)
        {
            throw new InvalidOperationException("This person already has an Active membership in the TeacherSpace.");
        }

        SpaceMember newMember = new SpaceMember
        {
            TeacherSpaceId = teacherSpaceId,
            PersonId = personId,
            RoleId = roleId,
            Status = "Active"
        };

        return SpaceMember.Insert(connectionFactory, newMember);
    }

    /// <summary>
    /// Ends an Active membership as Ended or Removed. The row is kept as history.
    /// </summary>
    public bool EndMembership(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberId,
        string newStatus)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (newStatus != "Ended" && newStatus != "Removed")
        {
            throw new ArgumentException("Membership can only be ended as Ended or Removed.", nameof(newStatus));
        }

        SpaceMember? member = SpaceMember.GetById(connectionFactory, spaceMemberId);
        if (member is null)
        {
            return false;
        }

        if (member.Status != "Active")
        {
            throw new InvalidOperationException("Only an Active membership can be ended.");
        }

        member.Status = newStatus;
        member.EndedAt = DateTime.UtcNow;
        return SpaceMember.Update(connectionFactory, member);
    }

    /// <summary>
    /// Adds or changes an individual Allow/Deny override for a member.
    /// </summary>
    public bool SetPermissionOverride(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberId,
        long permissionId,
        string effect,
        long assignedByPersonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (effect != "Allow" && effect != "Deny")
        {
            throw new ArgumentException("Effect must be Allow or Deny.", nameof(effect));
        }

        SpaceMember? member = SpaceMember.GetById(connectionFactory, spaceMemberId);
        if (member is null || member.Status != "Active")
        {
            throw new InvalidOperationException("Permission overrides require an Active member.");
        }

        Permission? permission = Permission.GetById(connectionFactory, permissionId);
        if (permission is null || permission.Scope != "TeacherSpace")
        {
            throw new InvalidOperationException("Only TeacherSpace permissions can be assigned to a member.");
        }

        if (Person.GetById(connectionFactory, assignedByPersonId) is null)
        {
            throw new InvalidOperationException("The assigning person does not exist.");
        }

        SpaceMemberPermission? existing = SpaceMemberPermission.GetAll(connectionFactory)
            .FirstOrDefault(item => item.SpaceMemberId == spaceMemberId && item.PermissionId == permissionId);

        if (existing is null)
        {
            SpaceMemberPermission.Insert(
                connectionFactory,
                new SpaceMemberPermission
                {
                    SpaceMemberId = spaceMemberId,
                    PermissionId = permissionId,
                    Effect = effect,
                    AssignedByPersonId = assignedByPersonId
                });
            return true;
        }

        existing.Effect = effect;
        existing.AssignedByPersonId = assignedByPersonId;
        return SpaceMemberPermission.Update(connectionFactory, existing);
    }

    public bool RemovePermissionOverride(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberPermissionId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return SpaceMemberPermission.Delete(connectionFactory, spaceMemberPermissionId);
    }

    public List<SpaceMember> GetMembers(DatabaseConnectionFactory connectionFactory, long teacherSpaceId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return SpaceMember.GetAll(connectionFactory)
            .Where(member => member.TeacherSpaceId == teacherSpaceId)
            .ToList();
    }

    public SpaceMember? GetActiveMembership(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long personId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return SpaceMember.GetAll(connectionFactory)
            .FirstOrDefault(member =>
                member.TeacherSpaceId == teacherSpaceId &&
                member.PersonId == personId &&
                member.Status == "Active");
    }
}
