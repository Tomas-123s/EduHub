using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Read model joining dbo.CoursePaymentReceipts with dbo.CoursePayments
/// so teachers can browse and search receipts by student name or receipt ID.
/// </summary>
public class TeacherReceiptSummary
{
    public long ReceiptId { get; set; }
    public long CoursePaymentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string StudentPhone { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public decimal FinalAmount { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string? ImageContentType { get; set; }
    public string? OriginalFileName { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime SubmittedAt { get; set; }
    public long? ReviewedByPersonId { get; set; }
    public string? ReviewerNameSnapshot { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewNotes { get; set; }
    public DateTime? ImageDeleteAfter { get; set; }
    public DateTime? ImageDeletedAt { get; set; }
    public bool HasImageData { get; set; }

    public static async Task<List<TeacherReceiptSummary>> GetByTeacherSpaceAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string? search = null,
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                r.CoursePaymentReceiptId,
                r.CoursePaymentId,
                p.StudentNameSnapshot,
                p.StudentPhoneSnapshot,
                p.CourseTitleSnapshot,
                p.FinalAmountSnapshot,
                p.PaymentMethod,
                p.Status AS PaymentStatus,
                r.ImageContentType,
                r.OriginalFileName,
                r.Status,
                r.SubmittedAt,
                r.ReviewedByPersonId,
                r.ReviewerNameSnapshot,
                r.ReviewedAt,
                r.ReviewNotes,
                r.ImageDeleteAfter,
                r.ImageDeletedAt,
                CASE
                    WHEN r.ImageData IS NOT NULL AND DATALENGTH(r.ImageData) > 0 THEN CAST(1 AS BIT)
                    ELSE CAST(0 AS BIT)
                END AS HasImageData
            FROM dbo.CoursePaymentReceipts r
            INNER JOIN dbo.CoursePayments p ON p.CoursePaymentId = r.CoursePaymentId
            WHERE p.TeacherSpaceIdSnapshot = @TeacherSpaceId
              AND (@Status IS NULL OR r.Status = @Status)
              AND (
                    @Search IS NULL
                    OR p.StudentNameSnapshot LIKE N'%' + @Search + N'%'
                    OR p.StudentPhoneSnapshot LIKE N'%' + @Search + N'%'
                    OR p.CourseTitleSnapshot LIKE N'%' + @Search + N'%'
                    OR CAST(r.CoursePaymentReceiptId AS NVARCHAR(30)) LIKE N'%' + @Search + N'%'
                    OR CAST(r.CoursePaymentId AS NVARCHAR(30)) LIKE N'%' + @Search + N'%'
              )
            ORDER BY
                CASE WHEN r.Status = N'Pending' THEN 0 ELSE 1 END,
                r.SubmittedAt DESC,
                r.CoursePaymentReceiptId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);

        command.Parameters.Add("@TeacherSpaceId", SqlDbType.BigInt).Value = teacherSpaceId;

        string? cleanSearch = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        var searchParam = command.Parameters.Add("@Search", SqlDbType.NVarChar, 200);
        searchParam.Value = (object?)cleanSearch ?? DBNull.Value;

        string? cleanStatus = string.IsNullOrWhiteSpace(status) ? null : status.Trim();
        var statusParam = command.Parameters.Add("@Status", SqlDbType.NVarChar, 20);
        statusParam.Value = (object?)cleanStatus ?? DBNull.Value;

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<TeacherReceiptSummary> items = new();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(new TeacherReceiptSummary
            {
                ReceiptId = reader.GetInt64(0),
                CoursePaymentId = reader.GetInt64(1),
                StudentName = reader.GetString(2),
                StudentPhone = reader.GetString(3),
                CourseTitle = reader.GetString(4),
                FinalAmount = reader.GetDecimal(5),
                PaymentMethod = reader.GetString(6),
                PaymentStatus = reader.GetString(7),
                ImageContentType = reader.IsDBNull(8) ? null : reader.GetString(8),
                OriginalFileName = reader.IsDBNull(9) ? null : reader.GetString(9),
                Status = reader.GetString(10),
                SubmittedAt = reader.GetDateTime(11),
                ReviewedByPersonId = reader.IsDBNull(12) ? null : reader.GetInt64(12),
                ReviewerNameSnapshot = reader.IsDBNull(13) ? null : reader.GetString(13),
                ReviewedAt = reader.IsDBNull(14) ? null : reader.GetDateTime(14),
                ReviewNotes = reader.IsDBNull(15) ? null : reader.GetString(15),
                ImageDeleteAfter = reader.IsDBNull(16) ? null : reader.GetDateTime(16),
                ImageDeletedAt = reader.IsDBNull(17) ? null : reader.GetDateTime(17),
                HasImageData = reader.GetBoolean(18),
            });
        }

        return items;
    }
}
