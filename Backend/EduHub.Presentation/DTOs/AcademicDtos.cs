namespace EduHub.Presentation.DTOs;

public record AcademicYearRequest(
    string Name,
    DateTime StartDate,
    DateTime EndDate,
    short PreservationGracePeriodDays,
    decimal? PreservationPrice,
    bool IsPreservationActive,
    bool IsActive);

public record PromoteStudentRequest(
    long StudentPersonId,
    long QualifyingPreservationRecordId,
    string ChangeReason);

public record CreateRoleRequest(string Name, string Scope, string? Description);

public record SetRoleActiveRequest(bool IsActive);

public record AssignGlobalRoleRequest(long UserAccountId, long RoleId);
