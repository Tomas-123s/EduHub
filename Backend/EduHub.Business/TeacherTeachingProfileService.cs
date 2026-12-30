using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

public class TeacherTeachingProfileService
{
    private static readonly HashSet<string> AllowedStages = new HashSet<string>(StringComparer.Ordinal)
    {
        "Primary", "Preparatory", "Secondary"
    };

    public Task<TeacherTeachingProfile?> GetAsync(DatabaseConnectionFactory connectionFactory, long personId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return TeacherTeachingProfile.GetAsync(connectionFactory, personId, cancellationToken);
    }

    public async Task<List<string>> GetAvailableSubjectsAsync(DatabaseConnectionFactory connectionFactory, IEnumerable<string> stages, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(stages);
        List<string> cleanStages = stages.Distinct(StringComparer.Ordinal).ToList();
        if (cleanStages.Any(stage => !AllowedStages.Contains(stage)))
            throw new ArgumentException("One or more teaching stages are invalid.", nameof(stages));
        return await TeachingSubject.GetAvailableForStagesAsync(connectionFactory, cleanStages, cancellationToken);
    }

    public async Task SaveAsync(DatabaseConnectionFactory connectionFactory, long personId, string subjectName, IEnumerable<string> stages, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(stages);
        string cleanSubject = InputValidator.RequireText(subjectName, nameof(subjectName), 100);
        List<string> cleanStages = stages.Distinct(StringComparer.Ordinal).ToList();
        if (cleanStages.Count == 0 || cleanStages.Any(stage => !AllowedStages.Contains(stage)))
            throw new ArgumentException("Choose at least one valid teaching stage.", nameof(stages));
        List<string> availableSubjects = await TeachingSubject.GetAvailableForStagesAsync(connectionFactory, cleanStages, cancellationToken);
        if (!availableSubjects.Contains(cleanSubject, StringComparer.Ordinal))
            throw new ArgumentException("Choose a subject available for every selected teaching stage.", nameof(subjectName));
        await TeacherTeachingProfile.SaveAsync(connectionFactory, personId, cleanSubject, cleanStages, cancellationToken);
    }
}
