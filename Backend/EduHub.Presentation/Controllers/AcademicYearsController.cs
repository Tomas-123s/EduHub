using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/academic-years")]
[Authorize]
public class AcademicYearsController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly AcademicYearService _academicYearService;
    private readonly StudentPromotionService _promotionService;
    private readonly ApiAccessHelper _accessHelper;

    public AcademicYearsController(
        DatabaseConnectionFactory connectionFactory,
        AcademicYearService academicYearService,
        StudentPromotionService promotionService,
        ApiAccessHelper accessHelper)
    {
        _connectionFactory = connectionFactory;
        _academicYearService = academicYearService;
        _promotionService = promotionService;
        _accessHelper = accessHelper;
    }

    [HttpGet]
    public async Task<ActionResult<List<AcademicYear>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await _academicYearService.GetAllAsync(_connectionFactory, cancellationToken));
    }

    [HttpGet("{academicYearId:long}")]
    public async Task<ActionResult<AcademicYear>> GetById(long academicYearId, CancellationToken cancellationToken)
    {
        AcademicYear? year = await _academicYearService.GetByIdAsync(_connectionFactory, academicYearId, cancellationToken);
        return year is null ? NotFound(new { error = "Academic year not found." }) : Ok(year);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] AcademicYearRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);

        long id = await _academicYearService.CreateAsync(
            _connectionFactory,
            request.Name,
            request.StartDate,
            request.EndDate,
            request.PreservationGracePeriodDays,
            request.PreservationPrice,
            request.IsPreservationActive,
            request.IsActive,
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { academicYearId = id }, new { academicYearId = id });
    }

    [HttpPut("{academicYearId:long}")]
    public async Task<IActionResult> Update(
        long academicYearId,
        [FromBody] AcademicYearRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);

        bool updated = await _academicYearService.UpdateAsync(
            _connectionFactory,
            academicYearId,
            request.Name,
            request.StartDate,
            request.EndDate,
            request.PreservationGracePeriodDays,
            request.PreservationPrice,
            request.IsPreservationActive,
            request.IsActive,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Academic year not found." });
    }

    [HttpPost("{academicYearId:long}/promote")]
    public async Task<IActionResult> PromoteStudent(
        long academicYearId,
        [FromBody] PromoteStudentRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);

        long historyId = await _promotionService.PromoteAsync(
            _connectionFactory,
            request.StudentPersonId,
            academicYearId,
            request.QualifyingPreservationRecordId,
            request.ChangeReason,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { studentStudyYearHistoryId = historyId });
    }
}
