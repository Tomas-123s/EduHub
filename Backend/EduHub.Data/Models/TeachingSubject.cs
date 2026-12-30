using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

public static class TeachingSubject
{
    public static async Task<List<string>> GetAvailableForStagesAsync(
        DatabaseConnectionFactory connectionFactory,
        IReadOnlyCollection<string> stages,
        CancellationToken cancellationToken = default)
    {
        if (stages.Count == 0) return new List<string>();

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = connection.CreateCommand();
        List<string> parameterNames = new List<string>();
        int index = 0;
        foreach (string stage in stages.Distinct(StringComparer.Ordinal))
        {
            string parameterName = $"@Stage{index++}";
            parameterNames.Add(parameterName);
            command.Parameters.Add(parameterName, SqlDbType.NVarChar, 20).Value = stage;
        }

        command.CommandText = $@"
            SELECT SubjectName
            FROM dbo.TeachingSubjects
            WHERE IsActive = 1 AND Stage IN ({string.Join(",", parameterNames)})
            GROUP BY SubjectName
            HAVING COUNT(DISTINCT Stage) = @StageCount
            ORDER BY SubjectName;";
        command.Parameters.Add("@StageCount", SqlDbType.Int).Value = parameterNames.Count;

        List<string> subjects = new List<string>();
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) subjects.Add(reader.GetString(0));
        return subjects;
    }

    public static async Task<List<string>> GetAllActiveAsync(
        DatabaseConnectionFactory connectionFactory,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT DISTINCT SubjectName
            FROM dbo.TeachingSubjects
            WHERE IsActive = 1
            ORDER BY SubjectName;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<string> subjects = new List<string>();
        while (await reader.ReadAsync(cancellationToken)) subjects.Add(reader.GetString(0));
        return subjects;
    }
}
