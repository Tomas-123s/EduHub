namespace EduHub.Business;

public class MemberPermissionStatus
{
    public long PermissionId { get; set; }

    public string PermissionKey { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsEnabled { get; set; }
}
