using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

public sealed class StudentTrackingService
{
    public Task<List<TrackedStudent>> GetTeacherStudentsAsync(
        DatabaseConnectionFactory connectionFactory, long teacherSpaceId, string mode, CancellationToken cancellationToken)
    {
        return StudentTracking.GetListAsync(connectionFactory, teacherSpaceId, mode, cancellationToken);
    }

    public Task<List<TrackedStudent>> GetAllStudentsAsync(
        DatabaseConnectionFactory connectionFactory, string mode, CancellationToken cancellationToken)
    {
        return StudentTracking.GetListAsync(connectionFactory, null, mode, cancellationToken);
    }

    public Task<StudentTrackingDetails?> GetStudentDetailsAsync(
        DatabaseConnectionFactory connectionFactory, long personId, long? teacherSpaceId, CancellationToken cancellationToken)
    {
        return StudentTracking.GetDetailsAsync(connectionFactory, personId, teacherSpaceId, cancellationToken);
    }
}
