using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/assessments")]
[Authorize]
public class AssessmentsController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly AssessmentService _assessmentService;
    private readonly AssessmentQuestionService _questionService;
    private readonly AssessmentAttemptService _attemptService;
    private readonly AssessmentSectionGateService _gateService;
    private readonly ApiAccessHelper _accessHelper;

    public AssessmentsController(
        DatabaseConnectionFactory connectionFactory,
        AssessmentService assessmentService,
        AssessmentQuestionService questionService,
        AssessmentAttemptService attemptService,
        AssessmentSectionGateService gateService,
        ApiAccessHelper accessHelper)
    {
        _connectionFactory = connectionFactory;
        _assessmentService = assessmentService;
        _questionService = questionService;
        _attemptService = attemptService;
        _gateService = gateService;
        _accessHelper = accessHelper;
    }

    [HttpGet("/api/courses/{courseId:long}/assessments")]
    public async Task<ActionResult<PagedResult<Assessment>>> GetPageByCourse(
        long courseId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _assessmentService.GetPageByCourseAsync(
            _connectionFactory,
            courseId,
            pageNumber,
            pageSize,
            cancellationToken));
    }

    [HttpGet("{assessmentId:long}")]
    public async Task<ActionResult<Assessment>> GetById(long assessmentId, CancellationToken cancellationToken)
    {
        Assessment? assessment = await _assessmentService.GetByIdAsync(_connectionFactory, assessmentId, cancellationToken);
        return assessment is null ? NotFound(new { error = "Assessment not found." }) : Ok(assessment);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateAssessmentRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureCourseAccessAsync(
            _connectionFactory, request.CourseId, User.GetPersonId(), SpacePermissions.AssessmentsManage, cancellationToken);

        long assessmentId = await _assessmentService.CreateAsync(
            _connectionFactory,
            request.CourseId,
            request.Title,
            request.Description,
            request.AssessmentType,
            request.TimeLimitMinutes,
            request.RandomizeQuestions,
            request.RandomizeOptions,
            request.AvailableAt,
            request.ClosedAt,
            request.CourseSectionId,
            request.LessonId,
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { assessmentId }, new { assessmentId });
    }

    [HttpPut("{assessmentId:long}")]
    public async Task<IActionResult> Update(
        long assessmentId,
        [FromBody] UpdateAssessmentRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureAssessmentAccessAsync(
            _connectionFactory, assessmentId, User.GetPersonId(), SpacePermissions.AssessmentsManage, cancellationToken);

        bool updated = await _assessmentService.UpdateAsync(
            _connectionFactory,
            assessmentId,
            request.Title,
            request.Description,
            request.AssessmentType,
            request.TimeLimitMinutes,
            request.RandomizeQuestions,
            request.RandomizeOptions,
            request.AvailableAt,
            request.ClosedAt,
            request.CourseSectionId,
            request.LessonId,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Assessment not found." });
    }

    [HttpGet("{assessmentId:long}/section-gate")]
    public async Task<ActionResult<AssessmentSectionGate?>> GetSectionGate(
        long assessmentId,
        CancellationToken cancellationToken)
    {
        if (User.GetAccountType() == "Student")
        {
            await _gateService.EnsureStudentCanAccessAssessmentAsync(
                _connectionFactory, assessmentId, User.GetPersonId(), cancellationToken);
        }
        else
        {
            await _accessHelper.EnsureAssessmentAccessAsync(
                _connectionFactory, assessmentId, User.GetPersonId(), SpacePermissions.AssessmentsManage, cancellationToken);
        }
        return Ok(await _gateService.GetByAssessmentIdAsync(_connectionFactory, assessmentId, cancellationToken));
    }

    [HttpPut("{assessmentId:long}/section-gate")]
    public async Task<IActionResult> SetSectionGate(
        long assessmentId,
        [FromBody] SetAssessmentSectionGateRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureAssessmentAccessAsync(
            _connectionFactory, assessmentId, User.GetPersonId(), SpacePermissions.AssessmentsManage, cancellationToken);
        await _gateService.SetGateAsync(
            _connectionFactory,
            assessmentId,
            request.CourseSectionId,
            request.RequiredScorePercentage,
            cancellationToken);
        return NoContent();
    }

    [HttpDelete("{assessmentId:long}/section-gate")]
    public async Task<IActionResult> RemoveSectionGate(long assessmentId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureAssessmentAccessAsync(
            _connectionFactory, assessmentId, User.GetPersonId(), SpacePermissions.AssessmentsManage, cancellationToken);
        bool removed = await _gateService.RemoveGateAsync(_connectionFactory, assessmentId, cancellationToken);
        return removed ? NoContent() : NotFound(new { error = "This exam has no section unlock rule." });
    }

    [HttpPut("{assessmentId:long}/published")]
    public async Task<IActionResult> SetPublished(
        long assessmentId,
        [FromBody] SetPublishedRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureAssessmentAccessAsync(
            _connectionFactory, assessmentId, User.GetPersonId(), SpacePermissions.AssessmentsManage, cancellationToken);

        bool updated = await _assessmentService.SetPublishedAsync(
            _connectionFactory,
            assessmentId,
            request.IsPublished,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Assessment not found." });
    }

    [HttpPost("{assessmentId:long}/reveal-answers")]
    public async Task<IActionResult> RevealAnswers(long assessmentId, CancellationToken cancellationToken)
    {
        // Business layer enforces that only the TeacherSpace owner can reveal answers.
        bool updated = await _assessmentService.RevealCorrectAnswersAsync(
            _connectionFactory,
            assessmentId,
            User.GetPersonId(),
            DateTime.UtcNow,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Assessment not found." });
    }

    [HttpGet("{assessmentId:long}/questions")]
    public async Task<ActionResult<List<AssessmentQuestion>>> GetQuestions(
        long assessmentId,
        CancellationToken cancellationToken)
    {
        if (User.GetAccountType() == "Student")
        {
            await _gateService.EnsureStudentCanAccessAssessmentAsync(
                _connectionFactory, assessmentId, User.GetPersonId(), cancellationToken);
        }
        return Ok(await _questionService.GetQuestionsAsync(_connectionFactory, assessmentId, cancellationToken));
    }

    [HttpPost("{assessmentId:long}/questions")]
    public async Task<IActionResult> AddQuestion(
        long assessmentId,
        [FromBody] QuestionRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureAssessmentAccessAsync(
            _connectionFactory, assessmentId, User.GetPersonId(), SpacePermissions.AssessmentsManage, cancellationToken);

        long questionId = await _questionService.AddQuestionAsync(
            _connectionFactory,
            assessmentId,
            request.QuestionType,
            request.QuestionText,
            request.SortOrder,
            request.MaximumMarks,
            request.TrueFalseCorrectAnswer,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { assessmentQuestionId = questionId });
    }

    [HttpPut("questions/{assessmentQuestionId:long}")]
    public async Task<IActionResult> UpdateQuestion(
        long assessmentQuestionId,
        [FromBody] QuestionRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureQuestionAccessAsync(
            _connectionFactory, assessmentQuestionId, User.GetPersonId(), SpacePermissions.AssessmentsManage, cancellationToken);

        bool updated = await _questionService.UpdateQuestionAsync(
            _connectionFactory,
            assessmentQuestionId,
            request.QuestionType,
            request.QuestionText,
            request.SortOrder,
            request.MaximumMarks,
            request.TrueFalseCorrectAnswer,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Question not found." });
    }

    [HttpDelete("questions/{assessmentQuestionId:long}")]
    public async Task<IActionResult> DeleteQuestion(long assessmentQuestionId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureQuestionAccessAsync(
            _connectionFactory, assessmentQuestionId, User.GetPersonId(), SpacePermissions.AssessmentsManage, cancellationToken);

        bool deleted = await _questionService.DeleteQuestionAsync(_connectionFactory, assessmentQuestionId, cancellationToken);
        return deleted ? NoContent() : NotFound(new { error = "Question not found." });
    }

    [HttpGet("questions/{assessmentQuestionId:long}/options")]
    public async Task<ActionResult<List<AssessmentQuestionOption>>> GetOptions(
        long assessmentQuestionId,
        CancellationToken cancellationToken)
    {
        if (User.GetAccountType() == "Student")
        {
            AssessmentQuestion question = await AssessmentQuestion.GetByIdAsync(
                _connectionFactory, assessmentQuestionId, cancellationToken)
                ?? throw new KeyNotFoundException("Assessment question not found.");
            await _gateService.EnsureStudentCanAccessAssessmentAsync(
                _connectionFactory, question.AssessmentId, User.GetPersonId(), cancellationToken);
        }
        return Ok(await _questionService.GetOptionsAsync(_connectionFactory, assessmentQuestionId, cancellationToken));
    }

    [HttpPost("questions/{assessmentQuestionId:long}/options")]
    public async Task<IActionResult> AddOption(
        long assessmentQuestionId,
        [FromBody] OptionRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureQuestionAccessAsync(
            _connectionFactory, assessmentQuestionId, User.GetPersonId(), SpacePermissions.AssessmentsManage, cancellationToken);

        long optionId = await _questionService.AddOptionAsync(
            _connectionFactory,
            assessmentQuestionId,
            request.OptionText,
            request.SortOrder,
            request.IsCorrect,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { assessmentQuestionOptionId = optionId });
    }

    [HttpPut("options/{assessmentQuestionOptionId:long}")]
    public async Task<IActionResult> UpdateOption(
        long assessmentQuestionOptionId,
        [FromBody] OptionRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureOptionAccessAsync(
            _connectionFactory, assessmentQuestionOptionId, User.GetPersonId(), SpacePermissions.AssessmentsManage, cancellationToken);

        bool updated = await _questionService.UpdateOptionAsync(
            _connectionFactory,
            assessmentQuestionOptionId,
            request.OptionText,
            request.SortOrder,
            request.IsCorrect,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Option not found." });
    }

    [HttpPost("questions/{assessmentQuestionId:long}/correct-option/{assessmentQuestionOptionId:long}")]
    public async Task<IActionResult> SetCorrectOption(
        long assessmentQuestionId,
        long assessmentQuestionOptionId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureQuestionAccessAsync(
            _connectionFactory, assessmentQuestionId, User.GetPersonId(), SpacePermissions.AssessmentsManage, cancellationToken);

        bool updated = await _questionService.SetCorrectOptionAsync(
            _connectionFactory,
            assessmentQuestionId,
            assessmentQuestionOptionId,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Question or option not found." });
    }

    [HttpDelete("options/{assessmentQuestionOptionId:long}")]
    public async Task<IActionResult> DeleteOption(long assessmentQuestionOptionId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureOptionAccessAsync(
            _connectionFactory, assessmentQuestionOptionId, User.GetPersonId(), SpacePermissions.AssessmentsManage, cancellationToken);

        bool deleted = await _questionService.DeleteOptionAsync(_connectionFactory, assessmentQuestionOptionId, cancellationToken);
        return deleted ? NoContent() : NotFound(new { error = "Option not found." });
    }

    [HttpPost("questions/{assessmentQuestionId:long}/images")]
    [RequestSizeLimit(ReceiptImageProcessor.MaxInputBytes + 1024 * 1024)]
    public async Task<IActionResult> AddQuestionImage(
        long assessmentQuestionId,
        IFormFile file,
        [FromForm] int sortOrder = 1,
        CancellationToken cancellationToken = default)
    {
        await _accessHelper.EnsureQuestionAccessAsync(
            _connectionFactory, assessmentQuestionId, User.GetPersonId(), SpacePermissions.AssessmentsManage, cancellationToken);

        byte[] bytes = await FormFileHelper.ReadBytesAsync(file, ReceiptImageProcessor.MaxInputBytes, cancellationToken);
        long imageId = await _questionService.AddImageAsync(
            _connectionFactory,
            assessmentQuestionId,
            bytes,
            file.ContentType,
            file.FileName,
            sortOrder,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { assessmentQuestionImageId = imageId });
    }

    [HttpDelete("images/{assessmentQuestionImageId:long}")]
    public async Task<IActionResult> DeleteQuestionImage(
        long assessmentQuestionImageId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureQuestionImageAccessAsync(
            _connectionFactory, assessmentQuestionImageId, User.GetPersonId(), SpacePermissions.AssessmentsManage, cancellationToken);

        bool deleted = await _questionService.DeleteImageAsync(
            _connectionFactory,
            assessmentQuestionImageId,
            cancellationToken);

        return deleted ? NoContent() : NotFound(new { error = "Question image not found." });
    }

    [HttpPost("{assessmentId:long}/attempts")]
    public async Task<IActionResult> StartAttempt(
        long assessmentId,
        [FromBody] StartAttemptRequest request,
        CancellationToken cancellationToken)
    {
        if (User.GetAccountType() == "Student")
        {
            await _gateService.EnsureStudentCanAccessAssessmentAsync(
                _connectionFactory, assessmentId, User.GetPersonId(), cancellationToken);
        }
        await _accessHelper.EnsureEnrollmentOwnerSelfAsync(
            _connectionFactory, request.CourseEnrollmentId, User.GetPersonId(), cancellationToken);

        long attemptId = await _attemptService.StartAttemptAsync(
            _connectionFactory,
            assessmentId,
            request.CourseEnrollmentId,
            DateTime.UtcNow,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { assessmentAttemptId = attemptId });
    }

    [HttpGet("attempts/{assessmentAttemptId:long}")]
    public async Task<ActionResult<AssessmentAttempt>> GetAttempt(
        long assessmentAttemptId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureAttemptSelfOrPermissionAsync(
            _connectionFactory, assessmentAttemptId, User.GetPersonId(), SpacePermissions.AssessmentsGrade, cancellationToken);

        AssessmentAttempt? attempt = await _attemptService.GetAttemptAsync(
            _connectionFactory,
            assessmentAttemptId,
            cancellationToken);

        return attempt is null ? NotFound(new { error = "Attempt not found." }) : Ok(attempt);
    }

    [HttpGet("enrollments/{courseEnrollmentId:long}/attempts")]
    public async Task<ActionResult<List<AssessmentAttempt>>> GetAttemptsForEnrollment(
        long courseEnrollmentId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureEnrollmentSelfOrPermissionAsync(
            _connectionFactory, courseEnrollmentId, User.GetPersonId(), SpacePermissions.AssessmentsGrade, cancellationToken);

        return Ok(await _attemptService.GetAttemptsForEnrollmentAsync(
            _connectionFactory,
            courseEnrollmentId,
            cancellationToken));
    }

    [HttpPost("attempts/{assessmentAttemptId:long}/answers")]
    public async Task<IActionResult> SaveAnswer(
        long assessmentAttemptId,
        [FromBody] SaveAnswerRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureAttemptStudentSelfAsync(
            _connectionFactory, assessmentAttemptId, User.GetPersonId(), cancellationToken);

        long studentAnswerId = await _attemptService.SaveAnswerAsync(
            _connectionFactory,
            assessmentAttemptId,
            request.AssessmentQuestionId,
            request.SelectedOptionId,
            request.BooleanAnswer,
            request.EssayText,
            cancellationToken);

        return Ok(new { studentAnswerId });
    }

    [HttpGet("attempts/{assessmentAttemptId:long}/answers")]
    public async Task<ActionResult<List<StudentAnswer>>> GetAnswers(
        long assessmentAttemptId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureAttemptSelfOrPermissionAsync(
            _connectionFactory, assessmentAttemptId, User.GetPersonId(), SpacePermissions.AssessmentsGrade, cancellationToken);

        return Ok(await _attemptService.GetAnswersAsync(
            _connectionFactory,
            assessmentAttemptId,
            cancellationToken));
    }

    [HttpPost("attempts/{assessmentAttemptId:long}/submit")]
    public async Task<ActionResult<AssessmentAttempt>> SubmitAttempt(
        long assessmentAttemptId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureAttemptStudentSelfAsync(
            _connectionFactory, assessmentAttemptId, User.GetPersonId(), cancellationToken);

        AssessmentAttempt attempt = await _attemptService.SubmitAttemptAsync(
            _connectionFactory,
            assessmentAttemptId,
            DateTime.UtcNow,
            cancellationToken);

        return Ok(attempt);
    }

    [HttpPost("answers/{studentAnswerId:long}/grade-essay")]
    public async Task<IActionResult> GradeEssay(
        long studentAnswerId,
        [FromBody] GradeEssayAnswerRequest request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        await _accessHelper.EnsureStudentAnswerGradeAccessAsync(
            _connectionFactory, studentAnswerId, actorPersonId, cancellationToken);

        bool graded = await _attemptService.GradeEssayAnswerAsync(
            _connectionFactory,
            studentAnswerId,
            actorPersonId,
            request.EarnedMarks,
            request.Feedback,
            DateTime.UtcNow,
            cancellationToken);

        return graded ? NoContent() : NotFound(new { error = "Answer not found." });
    }

    [HttpPost("attempts/{assessmentAttemptId:long}/expire")]
    public async Task<IActionResult> ExpireAttempt(long assessmentAttemptId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureAttemptSelfOrPermissionAsync(
            _connectionFactory, assessmentAttemptId, User.GetPersonId(), SpacePermissions.AssessmentsGrade, cancellationToken);

        bool expired = await _attemptService.ExpireAttemptIfNeededAsync(
            _connectionFactory,
            assessmentAttemptId,
            DateTime.UtcNow,
            cancellationToken);

        return Ok(new { expired });
    }
}
