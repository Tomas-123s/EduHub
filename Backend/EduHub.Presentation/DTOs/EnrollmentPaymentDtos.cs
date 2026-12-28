namespace EduHub.Presentation.DTOs;

public record CreateEnrollmentRequest(long CourseId, long SpaceMemberId, string Mode);

public record CreateDiscountRequest(
    long TeacherSpaceId,
    string Name,
    string DiscountType,
    decimal DiscountValue,
    DateTime StartsAt,
    DateTime? ExpiresAt = null,
    bool IsActive = true);

public record UpdateDiscountRequest(
    string Name,
    string DiscountType,
    decimal DiscountValue,
    DateTime StartsAt,
    DateTime? ExpiresAt = null,
    bool IsActive = true);

public record SetActiveRequest(bool IsActive);

public record CreateCoursePaymentRequest(
    long CourseEnrollmentId,
    string PaymentMethod,
    long? DiscountId = null);

public record ConfirmOfflineCashRequest(string? Notes = null);

public record ReviewReceiptRequest(bool Accept, string? ReviewNotes = null);

public record ReceiptMetadataResponse(
    long ReceiptId,
    string? ImageContentType,
    string? OriginalFileName,
    string Status,
    DateTime SubmittedAt,
    long? ReviewedByPersonId,
    string? ReviewerNameSnapshot,
    DateTime? ReviewedAt,
    string? ReviewNotes,
    DateTime? ImageDeleteAfter,
    DateTime? ImageDeletedAt,
    bool HasImageData);
