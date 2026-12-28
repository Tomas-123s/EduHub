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
    public async Task<long> PromoteAsync(
        DatabaseConnectionFactory connectionFactory,
        long studentPersonId,
        long academicYearId,
        long qualifyingPreservationRecordId,
        string changeReason,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanReason = InputValidator.RequireText(changeReason, nameof(changeReason), 200);

        StudentProfile? profile = await StudentProfile.GetByIdAsync(connectionFactory, studentPersonId, cancellationToken: cancellationToken);
        if (profile is null)
        {
            throw new InvalidOperationException("The student profile does not exist.");
        }

        if (await AcademicYear.GetByIdAsync(connectionFactory, academicYearId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("The academic year does not exist.");
        }

        SpacePreservationRecord? preservation =
            await SpacePreservationRecord.GetByIdAsync(connectionFactory, qualifyingPreservationRecordId, cancellationToken: cancellationToken);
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

        try
        {
            await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);

            List<SpaceMember> spaceMemberships = await SpaceMember.GetByTeacherSpaceAndPersonIdAsync(
                transaction,
                preservation.TeacherSpaceId.Value,
                studentPersonId,
                cancellationToken: cancellationToken);
            if (spaceMemberships.Count == 0)
            {
                throw new InvalidOperationException(
                    "The student does not belong to the TeacherSpace of the qualifying preservation record.");
            }

            List<StudentStudyYearHistory> history = await StudentStudyYearHistory.GetByPersonIdAsync(
                transaction,
                studentPersonId,
                cancellationToken: cancellationToken);
            if (history.Any(item => item.AcademicYearId == academicYearId))
            {
                throw new InvalidOperationException("This student was already promoted for the academic year.");
            }

            StudentProfile? currentProfile = await StudentProfile.GetByIdAsync(
                transaction,
                studentPersonId,
                cancellationToken: cancellationToken);
            if (currentProfile is null)
            {
                throw new InvalidOperationException("The student profile does not exist.");
            }

            StudyYear? currentYear = await StudyYear.GetByIdAsync(
                transaction,
                currentProfile.CurrentStudyYearId,
                cancellationToken: cancellationToken);
            if (currentYear is null)
            {
                throw new InvalidOperationException("The student's current study year does not exist.");
            }

            byte? nextStudyYearId = currentYear.NextStudyYearId;

            long historyId = await StudentStudyYearHistory.InsertAsync(
                transaction,
                new StudentStudyYearHistory
                {
                    StudentPersonId = studentPersonId,
                    AcademicYearId = academicYearId,
                    FromStudyYearId = currentYear.StudyYearId,
                    ToStudyYearId = nextStudyYearId,
                    QualifyingPreservationRecordId = qualifyingPreservationRecordId,
                    ChangeReason = cleanReason
                }, cancellationToken: cancellationToken);

            if (nextStudyYearId is not null)
            {
                currentProfile.CurrentStudyYearId = nextStudyYearId.Value;
                await StudentProfile.UpdateAsync(transaction, currentProfile, cancellationToken: cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return historyId;
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException("This student was already promoted for the academic year.", exception);
        }
    }

    public async Task<List<StudentStudyYearHistory>> GetHistoryAsync(
        DatabaseConnectionFactory connectionFactory,
        long studentPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await StudentStudyYearHistory.GetByPersonIdAsync(
            connectionFactory,
            studentPersonId,
            cancellationToken: cancellationToken);
    }
}
