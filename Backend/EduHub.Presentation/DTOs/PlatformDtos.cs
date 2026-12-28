namespace EduHub.Presentation.DTOs;

public record TeacherPlanRequest(
    string Name,
    decimal Price,
    short DurationDays,
    int? MaxStudents,
    int? MaxVideos,
    decimal? MaxStorageGB,
    int? MaxCourses,
    bool IsActive = true,
    short? DurationMonths = null,
    int? MaxOfflineStudents = null,
    int? MaxOnlineStudents = null,
    decimal OnlineStudentFee = 0,
    string OnlineStudentFeeType = "Fixed");

public record CreateSubscriptionRequest(
    long TeacherSpaceId,
    long TeacherPlanId,
    DateTime StartedAt,
    bool ActivateImmediately = false);

public record SetQuotaOverrideRequest(
    string LimitType,
    string OverrideMode,
    decimal? OverrideValue);

public record ConfigureCommissionRequest(
    string CommissionType,
    decimal CommissionValue,
    DateTime EffectiveFrom);

public record GenerateMonthlyStatementRequest(
    long TeacherSpaceId,
    int BillingYear,
    int BillingMonth);

public record ChangeCommissionDueDateRequest(
    string ChangeType,
    DateTime NewDueAt,
    string Reason);

public record WaiveCommissionRequest(string Reason);

public record CreatePreservationRecordRequest(long TeacherSpaceId, long AcademicYearId);
