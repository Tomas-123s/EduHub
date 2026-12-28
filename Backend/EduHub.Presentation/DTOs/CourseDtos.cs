namespace EduHub.Presentation.DTOs;

public record CreateCourseRequest(
    long TeacherSpaceId,
    string Title,
    string? Description,
    decimal OriginalPrice,
    List<byte> StudyYearIds);

public record UpdateCourseRequest(
    string Title,
    string? Description,
    decimal OriginalPrice);

public record SetPublishedRequest(bool IsPublished);

public record CreateSectionRequest(string Title, string? Description, int SortOrder);

public record CreateLessonRequest(
    string Title,
    string? Description,
    int SortOrder,
    bool IsPublished = false,
    DateTime? AvailableAt = null);

public record UpdateLessonRequest(
    string Title,
    string? Description,
    int SortOrder,
    DateTime? AvailableAt = null);

public record CreateVideoRequest(
    string Title,
    string? ProviderVideoId = null,
    decimal? ProviderStorageGB = null);

public record SetProviderVideoIdRequest(string ProviderVideoId);

public record UpdateVideoStatusRequest(string ProcessingStatus, decimal? ProviderStorageGB = null);

public record RecordVideoDeleteFailureRequest(string ErrorMessage);
