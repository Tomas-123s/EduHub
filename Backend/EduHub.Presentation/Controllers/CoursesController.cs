using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/courses")]
[Authorize]
public class CoursesController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly CourseService _courseService;
    private readonly CourseContentService _contentService;
    private readonly VideoService _videoService;
    private readonly AssessmentSectionGateService _gateService;
    private readonly QuotaService _quotaService;
    private readonly ApiAccessHelper _accessHelper;

    public CoursesController(
        DatabaseConnectionFactory connectionFactory,
        CourseService courseService,
        CourseContentService contentService,
        VideoService videoService,
        AssessmentSectionGateService gateService,
        QuotaService quotaService,
        ApiAccessHelper accessHelper)
    {
        _connectionFactory = connectionFactory;
        _courseService = courseService;
        _contentService = contentService;
        _videoService = videoService;
        _gateService = gateService;
        _quotaService = quotaService;
        _accessHelper = accessHelper;
    }

    [HttpGet("/api/teacher-spaces/{teacherSpaceId:long}/courses")]
    public async Task<ActionResult<PagedResult<Course>>> GetPageBySpace(
        long teacherSpaceId,
        [FromQuery] bool publishedOnly = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] byte? studyYearId = null,
        [FromQuery] bool forMyStudyYear = false,
        CancellationToken cancellationToken = default)
    {
        if (!publishedOnly)
        {
            await _accessHelper.EnsureSpacePermissionAsync(
                _connectionFactory, teacherSpaceId, User.GetPersonId(), SpacePermissions.CoursesManage, cancellationToken);
        }

        byte? effectiveStudyYearId = studyYearId;
        if (forMyStudyYear)
        {
            StudentProfile? student = await StudentProfile.GetByIdAsync(
                _connectionFactory, User.GetPersonId(), cancellationToken);
            if (student is not null)
            {
                effectiveStudyYearId = student.CurrentStudyYearId;
            }
        }

        return Ok(await _courseService.GetPageBySpaceAsync(
            _connectionFactory,
            teacherSpaceId,
            publishedOnly,
            pageNumber,
            pageSize,
            effectiveStudyYearId,
            cancellationToken));
    }

    [HttpGet("{courseId:long}/image")]
    [AllowAnonymous]
    public async Task<IActionResult> GetCourseImage(long courseId, CancellationToken cancellationToken)
    {
        var image = await _courseService.GetImageAsync(_connectionFactory, courseId, cancellationToken);
        if (image is null) return NotFound();
        Response.Headers.CacheControl = "public, max-age=300";
        return File(image.Value.Data, image.Value.ContentType);
    }

    [HttpPut("{courseId:long}/image")]
    [RequestSizeLimit(ReceiptImageProcessor.MaxInputBytes + 1024 * 1024)]
    public async Task<IActionResult> UploadCourseImage(long courseId, IFormFile file, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureCourseAccessAsync(_connectionFactory, courseId, User.GetPersonId(), SpacePermissions.CoursesManage, cancellationToken);
        byte[] bytes = await FormFileHelper.ReadBytesAsync(file, ReceiptImageProcessor.MaxInputBytes, cancellationToken);
        bool updated = await _courseService.UpdateImageAsync(_connectionFactory, courseId, bytes, file.ContentType, file.FileName, cancellationToken);
        return updated ? NoContent() : NotFound(new { error = "Course not found." });
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateCourseRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpacePermissionAsync(
            _connectionFactory, request.TeacherSpaceId, User.GetPersonId(), SpacePermissions.CoursesManage, cancellationToken);

        long courseId = await _courseService.CreateAsync(
            _connectionFactory,
            request.TeacherSpaceId,
            request.Title,
            request.Description,
            request.OriginalPrice,
            request.StudyYearIds,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { courseId });
    }

    [HttpPut("{courseId:long}")]
    public async Task<IActionResult> Update(
        long courseId,
        [FromBody] UpdateCourseRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureCourseAccessAsync(
            _connectionFactory, courseId, User.GetPersonId(), SpacePermissions.CoursesManage, cancellationToken);

        bool updated = await _courseService.UpdateAsync(
            _connectionFactory,
            courseId,
            request.Title,
            request.Description,
            request.OriginalPrice,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Course not found." });
    }

    [HttpPut("{courseId:long}/published")]
    public async Task<IActionResult> SetPublished(
        long courseId,
        [FromBody] SetPublishedRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureCourseAccessAsync(
            _connectionFactory, courseId, User.GetPersonId(), SpacePermissions.CoursesManage, cancellationToken);

        bool updated = await _courseService.SetPublishedAsync(
            _connectionFactory,
            courseId,
            request.IsPublished,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Course not found." });
    }

    [HttpDelete("{courseId:long}")]
    public async Task<IActionResult> SoftDelete(long courseId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureCourseAccessAsync(
            _connectionFactory, courseId, User.GetPersonId(), SpacePermissions.CoursesManage, cancellationToken);

        bool deleted = await _courseService.SoftDeleteAsync(_connectionFactory, courseId, cancellationToken);
        return deleted ? NoContent() : NotFound(new { error = "Course not found." });
    }

    [HttpGet("{courseId:long}/study-years")]
    public async Task<ActionResult<List<byte>>> GetStudyYears(long courseId, CancellationToken cancellationToken)
    {
        return Ok(await _courseService.GetStudyYearIdsAsync(_connectionFactory, courseId, cancellationToken));
    }

    [HttpPost("{courseId:long}/study-years/{studyYearId:int}")]
    public async Task<IActionResult> AddStudyYear(
        long courseId,
        byte studyYearId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureCourseAccessAsync(
            _connectionFactory, courseId, User.GetPersonId(), SpacePermissions.CoursesManage, cancellationToken);

        bool added = await _courseService.AddStudyYearAsync(_connectionFactory, courseId, studyYearId, cancellationToken);
        return added ? NoContent() : BadRequest(new { error = "Study year could not be added." });
    }

    [HttpDelete("{courseId:long}/study-years/{studyYearId:int}")]
    public async Task<IActionResult> RemoveStudyYear(
        long courseId,
        byte studyYearId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureCourseAccessAsync(
            _connectionFactory, courseId, User.GetPersonId(), SpacePermissions.CoursesManage, cancellationToken);

        bool removed = await _courseService.RemoveStudyYearAsync(_connectionFactory, courseId, studyYearId, cancellationToken);
        return removed ? NoContent() : NotFound(new { error = "Course study year mapping not found." });
    }

    [HttpGet("{courseId:long}/sections")]
    public async Task<ActionResult<List<CourseSection>>> GetSections(long courseId, CancellationToken cancellationToken)
    {
        return Ok(await _contentService.GetSectionsAsync(_connectionFactory, courseId, cancellationToken));
    }

    [HttpGet("{courseId:long}/section-access")]
    public async Task<IActionResult> GetSectionAccess(long courseId, CancellationToken cancellationToken)
    {
        if (User.GetAccountType() == "Student")
        {
            return Ok(await _gateService.GetCourseAccessAsync(
                _connectionFactory, courseId, User.GetPersonId(), cancellationToken));
        }

        List<CourseSection> sections = await _contentService.GetSectionsAsync(
            _connectionFactory, courseId, cancellationToken);
        return Ok(sections.Select(section => new CourseSectionAccess(
            section.CourseSectionId, false, null, null, null, null)).ToList());
    }

    [HttpPost("{courseId:long}/sections")]
    public async Task<IActionResult> AddSection(
        long courseId,
        [FromBody] CreateSectionRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureCourseAccessAsync(
            _connectionFactory, courseId, User.GetPersonId(), SpacePermissions.ContentManage, cancellationToken);

        long sectionId = await _contentService.AddSectionAsync(
            _connectionFactory,
            courseId,
            request.Title,
            request.Description,
            request.SortOrder,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { courseSectionId = sectionId });
    }

    [HttpPut("sections/{courseSectionId:long}")]
    public async Task<IActionResult> UpdateSection(
        long courseSectionId,
        [FromBody] CreateSectionRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSectionAccessAsync(
            _connectionFactory, courseSectionId, User.GetPersonId(), SpacePermissions.ContentManage, cancellationToken);

        bool updated = await _contentService.UpdateSectionAsync(
            _connectionFactory,
            courseSectionId,
            request.Title,
            request.Description,
            request.SortOrder,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Course section not found." });
    }

    [HttpGet("sections/{courseSectionId:long}/lessons")]
    public async Task<ActionResult<List<Lesson>>> GetLessons(long courseSectionId, CancellationToken cancellationToken)
    {
        if (User.GetAccountType() == "Student")
        {
            await _gateService.EnsureStudentCanAccessSectionAsync(
                _connectionFactory, courseSectionId, User.GetPersonId(), cancellationToken);
        }
        return Ok(await _contentService.GetLessonsAsync(_connectionFactory, courseSectionId, cancellationToken));
    }

    [HttpPost("sections/{courseSectionId:long}/lessons")]
    public async Task<IActionResult> AddLesson(
        long courseSectionId,
        [FromBody] CreateLessonRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSectionAccessAsync(
            _connectionFactory, courseSectionId, User.GetPersonId(), SpacePermissions.ContentManage, cancellationToken);

        long lessonId = await _contentService.AddLessonAsync(
            _connectionFactory,
            courseSectionId,
            request.Title,
            request.Description,
            request.SortOrder,
            request.IsPublished,
            request.AvailableAt,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { lessonId });
    }

    [HttpPut("lessons/{lessonId:long}")]
    public async Task<IActionResult> UpdateLesson(
        long lessonId,
        [FromBody] UpdateLessonRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureLessonAccessAsync(
            _connectionFactory, lessonId, User.GetPersonId(), SpacePermissions.ContentManage, cancellationToken);

        bool updated = await _contentService.UpdateLessonAsync(
            _connectionFactory,
            lessonId,
            request.Title,
            request.Description,
            request.SortOrder,
            request.AvailableAt,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Lesson not found." });
    }

    [HttpPut("lessons/{lessonId:long}/published")]
    public async Task<IActionResult> SetLessonPublished(
        long lessonId,
        [FromBody] SetPublishedRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureLessonAccessAsync(
            _connectionFactory, lessonId, User.GetPersonId(), SpacePermissions.ContentManage, cancellationToken);

        bool updated = await _contentService.SetLessonPublishedAsync(
            _connectionFactory,
            lessonId,
            request.IsPublished,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Lesson not found." });
    }

    [HttpGet("lessons/{lessonId:long}/videos")]
    public async Task<ActionResult<List<Video>>> GetVideos(long lessonId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureLessonAccessAsync(
            _connectionFactory, lessonId, User.GetPersonId(), SpacePermissions.VideosManage, cancellationToken);

        return Ok(await _videoService.GetByLessonAsync(_connectionFactory, lessonId, cancellationToken));
    }

    [HttpPost("lessons/{lessonId:long}/videos")]
    public async Task<IActionResult> CreateVideo(
        long lessonId,
        [FromBody] CreateVideoRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureLessonAccessAsync(
            _connectionFactory, lessonId, User.GetPersonId(), SpacePermissions.VideosManage, cancellationToken);

        if (request.ProviderStorageGB is > 0)
        {
            Lesson? lesson = await Lesson.GetByIdAsync(_connectionFactory, lessonId, cancellationToken);
            CourseSection? section = lesson is null
                ? null
                : await CourseSection.GetByIdAsync(_connectionFactory, lesson.CourseSectionId, cancellationToken);
            Course? course = section is null
                ? null
                : await Course.GetByIdAsync(_connectionFactory, section.CourseId, cancellationToken);

            if (course is not null && !await _quotaService.CanAddAsync(
                    _connectionFactory,
                    course.TeacherSpaceId,
                    "StorageGB",
                    request.ProviderStorageGB.Value,
                    cancellationToken))
            {
                return Conflict(new { error = "The TeacherSpace storage limit would be exceeded." });
            }
        }
        long videoId = await _videoService.CreateAsync(
            _connectionFactory,
            lessonId,
            request.Title,
            request.ProviderVideoId,
            request.ProviderStorageGB,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { videoId });
    }

    [HttpPut("videos/{videoId:long}/provider-id")]
    public async Task<IActionResult> SetProviderVideoId(
        long videoId,
        [FromBody] SetProviderVideoIdRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureVideoAccessAsync(
            _connectionFactory, videoId, User.GetPersonId(), SpacePermissions.VideosManage, cancellationToken);

        bool updated = await _videoService.SetProviderVideoIdAsync(
            _connectionFactory,
            videoId,
            request.ProviderVideoId,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Video not found." });
    }

    [HttpPut("videos/{videoId:long}/status")]
    public async Task<IActionResult> UpdateVideoStatus(
        long videoId,
        [FromBody] UpdateVideoStatusRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureVideoAccessAsync(
            _connectionFactory, videoId, User.GetPersonId(), SpacePermissions.VideosManage, cancellationToken);

        bool updated = await _videoService.UpdateProcessingStatusAsync(
            _connectionFactory,
            videoId,
            request.ProcessingStatus,
            request.ProviderStorageGB,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Video not found." });
    }

    [HttpPost("videos/{videoId:long}/request-delete")]
    public async Task<IActionResult> RequestVideoDelete(long videoId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureVideoAccessAsync(
            _connectionFactory, videoId, User.GetPersonId(), SpacePermissions.VideosManage, cancellationToken);

        bool updated = await _videoService.RequestDeletionAsync(_connectionFactory, videoId, cancellationToken);
        return updated ? NoContent() : NotFound(new { error = "Video not found." });
    }

    [HttpPost("videos/{videoId:long}/delete-failure")]
    public async Task<IActionResult> RecordVideoDeleteFailure(
        long videoId,
        [FromBody] RecordVideoDeleteFailureRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureVideoAccessAsync(
            _connectionFactory, videoId, User.GetPersonId(), SpacePermissions.VideosManage, cancellationToken);

        bool updated = await _videoService.RecordDeleteFailureAsync(
            _connectionFactory,
            videoId,
            request.ErrorMessage,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Video not found." });
    }

    [HttpPost("videos/{videoId:long}/confirm-deleted")]
    public async Task<IActionResult> ConfirmVideoDeleted(long videoId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureVideoAccessAsync(
            _connectionFactory, videoId, User.GetPersonId(), SpacePermissions.VideosManage, cancellationToken);

        bool updated = await _videoService.ConfirmDeletedAsync(_connectionFactory, videoId, cancellationToken);
        return updated ? NoContent() : NotFound(new { error = "Video not found." });
    }

    [HttpGet("videos/{videoId:long}/can-play")]
    public async Task<IActionResult> CanPlayVideo(long videoId, CancellationToken cancellationToken)
    {
        if (User.GetAccountType() == "Student")
        {
            Video? video = await Video.GetByIdAsync(_connectionFactory, videoId, cancellationToken: cancellationToken);
            if (video is not null)
            {
                Lesson? lesson = await Lesson.GetByIdAsync(_connectionFactory, video.LessonId, cancellationToken: cancellationToken);
                if (lesson is not null)
                {
                    await _gateService.EnsureStudentCanAccessSectionAsync(
                        _connectionFactory, lesson.CourseSectionId, User.GetPersonId(), cancellationToken);
                }
            }
        }

        bool allowed = await _videoService.CanPlayVideoAsync(
            _connectionFactory,
            User.GetPersonId(),
            videoId,
            DateTime.UtcNow,
            cancellationToken);

        return Ok(new { videoId, canPlay = allowed });
    }

    [HttpPost("videos/{videoId:long}/start")]
    public async Task<IActionResult> StartVideo(long videoId, CancellationToken cancellationToken)
    {
        int? remainingStarts = await _videoService.StartVideoAsync(
            _connectionFactory, User.GetPersonId(), videoId, cancellationToken);

        if (remainingStarts is null)
        {
            return Conflict(new
            {
                error = "انتهت مرات مشاهدة هذا الفيديو. الحد الأقصى 3 مرات.",
                videoId,
                maximumStarts = VideoPlaybackAttempt.MaximumStarts,
                remainingStarts = 0
            });
        }

        return Ok(new
        {
            videoId,
            started = true,
            maximumStarts = VideoPlaybackAttempt.MaximumStarts,
            remainingStarts
        });
    }
}
