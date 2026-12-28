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
    public async Task<List<StudyYear>> GetAllAsync(DatabaseConnectionFactory connectionFactory, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await StudyYear.GetAllAsync(connectionFactory, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Returns one study year by its identifier, or null when it does not exist.
    /// </summary>
    public async Task<StudyYear?> GetByIdAsync(DatabaseConnectionFactory connectionFactory, byte studyYearId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (studyYearId < 1 || studyYearId > 12)
        {
            throw new ArgumentOutOfRangeException(
                nameof(studyYearId),
                "StudyYearId must be between 1 and 12.");
        }

        return await StudyYear.GetByIdAsync(connectionFactory, studyYearId, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Returns the next study year for a student's current grade.
    /// Returns null when the current study year does not exist or has no next year
    /// (Secondary 3 is the final grade).
    /// </summary>
    public async Task<StudyYear?> GetNextStudyYearAsync(DatabaseConnectionFactory connectionFactory, byte currentStudyYearId, CancellationToken cancellationToken = default)
    {
        StudyYear? current = await GetByIdAsync(connectionFactory, currentStudyYearId, cancellationToken: cancellationToken);
        if (current?.NextStudyYearId is null)
        {
            return null;
        }

        return await StudyYear.GetByIdAsync(connectionFactory, current.NextStudyYearId.Value, cancellationToken: cancellationToken);
    }
}
