using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>Small, role-scoped person result used by name and ID suggestions.</summary>
public class PersonLookupResult
{
    public long PersonId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public static async Task<List<PersonLookupResult>> SearchAvailableStudentsForSpaceAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string search,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TOP (10) p.PersonId, p.FullName
            FROM dbo.People p
            INNER JOIN dbo.UserAccounts ua ON ua.PersonId = p.PersonId
            INNER JOIN dbo.StudentProfiles sp ON sp.PersonId = p.PersonId
            WHERE ua.AccountType = N'Student'
              AND ua.AccountStatus = N'Active'
              AND (p.FullName LIKE N'%' + @Search + N'%'
                   OR TRY_CONVERT(BIGINT, @Search) = p.PersonId)
              AND NOT EXISTS
              (
                  SELECT 1
                  FROM dbo.SpaceMembers sm
                  WHERE sm.TeacherSpaceId = @TeacherSpaceId
                    AND sm.PersonId = p.PersonId
                    AND sm.Status = N'Active'
                    AND (sm.AccessExpiresAt IS NULL OR sm.AccessExpiresAt > SYSUTCDATETIME())
              )
            ORDER BY CASE WHEN TRY_CONVERT(BIGINT, @Search) = p.PersonId THEN 0 ELSE 1 END,
                     p.FullName, p.PersonId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@TeacherSpaceId", SqlDbType.BigInt).Value = teacherSpaceId;
        command.Parameters.Add("@Search", SqlDbType.NVarChar, 200).Value = search.Trim();

        List<PersonLookupResult> results = new List<PersonLookupResult>();
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new PersonLookupResult
            {
                PersonId = reader.GetInt64(0),
                FullName = reader.GetString(1)
            });
        }

        return results;
    }
}
