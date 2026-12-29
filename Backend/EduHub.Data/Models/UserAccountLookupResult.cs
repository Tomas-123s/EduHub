using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

public class UserAccountLookupResult
{
    public long UserAccountId { get; set; }

    public long PersonId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string LoginPhone { get; set; } = string.Empty;

    public string AccountType { get; set; } = string.Empty;

    public static async Task<List<UserAccountLookupResult>> SearchAsync(
        DatabaseConnectionFactory connectionFactory,
        string search,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TOP (10) ua.UserAccountId, p.PersonId, p.FullName, ua.LoginPhone, ua.AccountType
            FROM dbo.UserAccounts ua
            INNER JOIN dbo.People p ON p.PersonId = ua.PersonId
            WHERE p.FullName LIKE N'%' + @Search + N'%'
               OR TRY_CONVERT(BIGINT, @Search) = ua.UserAccountId
               OR TRY_CONVERT(BIGINT, @Search) = p.PersonId
            ORDER BY CASE WHEN TRY_CONVERT(BIGINT, @Search) IN (ua.UserAccountId, p.PersonId) THEN 0 ELSE 1 END,
                     p.FullName, ua.UserAccountId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Search", SqlDbType.NVarChar, 200).Value = search.Trim();

        List<UserAccountLookupResult> results = new List<UserAccountLookupResult>();
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new UserAccountLookupResult
            {
                UserAccountId = reader.GetInt64(0),
                PersonId = reader.GetInt64(1),
                FullName = reader.GetString(2),
                LoginPhone = reader.GetString(3),
                AccountType = reader.GetString(4)
            });
        }

        return results;
    }
}
