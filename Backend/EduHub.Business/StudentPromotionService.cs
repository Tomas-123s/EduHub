using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Applies the once-per-academic-year student promotion rule and retains history.
/// </summary>
public class StudentPromotionService
{
    /// <summary>
    /// Promotes a student once for an academic year when a qualifying confirmed
    /// preservation record exists for a TeacherSpace the student belongs to.
    /// </summary>
    public long Promote(
        DatabaseConnectionFactory connectionFactory,
        long studentPersonId,
        long academicYearId,
        long qualifyingPreservationRecordId,
        string changeReason)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanReason = changeReason?.Trim() ?? string.Empty;
        if (cleanReason.Length == 0 || cleanReason.Length > 200)
        {
            throw new ArgumentException("Change reason is required and must be 200 characters or fewer.", nameof(changeReason));
        }

        StudentProfile? profile = StudentProfile.GetById(connectionFactory, studentPersonId);
        if (profile is null)
        {
            throw new InvalidOperationException("The student profile does not exist.");
        }

        if (AcademicYear.GetById(connectionFactory, academicYearId) is null)
        {
            throw new InvalidOperationException("The academic year does not exist.");
        }

        SpacePreservationRecord? preservation =
            SpacePreservationRecord.GetById(connectionFactory, qualifyingPreservationRecordId);
        if (preservation is null ||
            preservation.Status != "Confirmed" ||
            preservation.AcademicYearId != academicYearId)
        {
            throw new InvalidOperationException(
                "Promotion requires a confirmed preservation record for the same academic year.");
        }

        if (preservation.TeacherSpaceId is null)
        {
            throw new InvalidOperationException("The qualifying preservation record has no current TeacherSpace.");
        }

        bool belongsToSpace = SpaceMember.GetAll(connectionFactory).Any(member =>
            member.TeacherSpaceId == preservation.TeacherSpaceId.Value &&
            member.PersonId == studentPersonId);
        if (!belongsToSpace)
        {
            throw new InvalidOperationException(
                "The student does not belong to the TeacherSpace of the qualifying preservation record.");
        }

        bool alreadyPromoted = StudentStudyYearHistory.GetAll(connectionFactory).Any(history =>
            history.StudentPersonId == studentPersonId &&
            history.AcademicYearId == academicYearId);
        if (alreadyPromoted)
        {
            throw new InvalidOperationException("This student was already promoted for the academic year.");
        }

        StudyYear? currentYear = StudyYear.GetById(connectionFactory, profile.CurrentStudyYearId);
        if (currentYear is null)
        {
            throw new InvalidOperationException("The student's current study year does not exist.");
        }

        byte? nextStudyYearId = currentYear.NextStudyYearId;

        long historyId = StudentStudyYearHistory.Insert(
            connectionFactory,
            new StudentStudyYearHistory
            {
                StudentPersonId = studentPersonId,
                AcademicYearId = academicYearId,
                FromStudyYearId = currentYear.StudyYearId,
                ToStudyYearId = nextStudyYearId,
                QualifyingPreservationRecordId = qualifyingPreservationRecordId,
                ChangeReason = cleanReason
            });

        if (nextStudyYearId is not null)
        {
            profile.CurrentStudyYearId = nextStudyYearId.Value;
            StudentProfile.Update(connectionFactory, profile);
        }

        return historyId;
    }

    public List<StudentStudyYearHistory> GetHistory(
        DatabaseConnectionFactory connectionFactory,
        long studentPersonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return StudentStudyYearHistory.GetAll(connectionFactory)
            .Where(history => history.StudentPersonId == studentPersonId)
            .OrderByDescending(history => history.ChangedAt)
            .ToList();
    }
}
