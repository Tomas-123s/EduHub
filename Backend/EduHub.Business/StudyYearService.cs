using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Provides the fixed Egyptian study years and their promotion path.
/// The twelve study years are seeded by the database and are not created or deleted here.
/// </summary>
public class StudyYearService
{
    /// <summary>
    /// Returns all study years ordered by StudyYearId.
    /// </summary>
    public List<StudyYear> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return StudyYear.GetAll(connectionFactory);
    }

    /// <summary>
    /// Returns one study year by its identifier, or null when it does not exist.
    /// </summary>
    public StudyYear? GetById(DatabaseConnectionFactory connectionFactory, byte studyYearId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (studyYearId < 1 || studyYearId > 12)
        {
            throw new ArgumentOutOfRangeException(
                nameof(studyYearId),
                "StudyYearId must be between 1 and 12.");
        }

        return StudyYear.GetById(connectionFactory, studyYearId);
    }

    /// <summary>
    /// Returns the next study year for a student's current grade.
    /// Returns null when the current study year does not exist or has no next year
    /// (Secondary 3 is the final grade).
    /// </summary>
    public StudyYear? GetNextStudyYear(DatabaseConnectionFactory connectionFactory, byte currentStudyYearId)
    {
        StudyYear? current = GetById(connectionFactory, currentStudyYearId);
        if (current?.NextStudyYearId is null)
        {
            return null;
        }

        return StudyYear.GetById(connectionFactory, current.NextStudyYearId.Value);
    }
}
