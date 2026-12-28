namespace EduHub.Presentation.DTOs;

public record CreateTeacherSpaceRequest(long OwnerPersonId, string Name);

public record UpdateTeacherSpaceNameRequest(string Name);

public record AddSpaceMemberRequest(long PersonId, long RoleId);

public record CreateAssistantMemberRequest(
    string FullName,
    string Phone,
    string? Email,
    string Password);

public record EndSpaceMemberRequest(string NewStatus);

public record SetPermissionOverrideRequest(long PermissionId, string Effect);

public record AddBlockingReasonRequest(
    string ReasonType,
    long? MonthlyCommissionStatementId = null,
    long? TeacherSubscriptionId = null,
    long? SpacePreservationRecordId = null,
    string? Details = null);

public record ResolveBlockingReasonRequest(string NewStatus, string? ResolutionNote = null);

public record CreatePostRequest(string Content, string Audience);

public record UpdatePostRequest(string Content, string Audience);
