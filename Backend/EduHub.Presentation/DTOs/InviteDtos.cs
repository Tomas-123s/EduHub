namespace EduHub.Presentation.DTOs;

public record CreateInviteRequest(int ExpiryHours = 72);

public record InviteCreatedResponse(
    string Token,
    string InvitePath,
    string AccountType,
    DateTime ExpiresAtUtc);

public record InviteInfoResponse(
    string AccountType,
    string? TeacherSpaceName,
    DateTime ExpiresAtUtc);

public record AcceptInviteRequest(
    string Token,
    string FullName,
    string Phone,
    string? Email,
    string Password,
    string? SubjectName = null,
    List<string>? Stages = null);
