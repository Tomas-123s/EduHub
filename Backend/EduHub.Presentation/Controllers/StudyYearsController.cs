using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/study-years")]
public class StudyYearsController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly StudyYearService _studyYearService;
    private readonly AppCacheHelper _cache;

    public StudyYearsController(
        DatabaseConnectionFactory connectionFactory,
        StudyYearService studyYearService,
        AppCacheHelper cache)
    {
        _connectionFactory = connectionFactory;
        _studyYearService = studyYearService;
        _cache = cache;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<StudyYear>>> GetAll(CancellationToken cancellationToken)
    {
        List<StudyYear> years = await _cache.GetOrCreateAsync(
            _cache.StudyYearsKey,
            TimeSpan.FromHours(24),
            () => _studyYearService.GetAllAsync(_connectionFactory, cancellationToken));

        return Ok(years);
    }

    [HttpGet("{studyYearId:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<StudyYear>> GetById(byte studyYearId, CancellationToken cancellationToken)
    {
        StudyYear? year = await _studyYearService.GetByIdAsync(_connectionFactory, studyYearId, cancellationToken);
        return year is null ? NotFound(new { error = "Study year not found." }) : Ok(year);
    }

    [HttpGet("{studyYearId:int}/next")]
    [AllowAnonymous]
    public async Task<ActionResult<StudyYear>> GetNext(byte studyYearId, CancellationToken cancellationToken)
    {
        StudyYear? next = await _studyYearService.GetNextStudyYearAsync(_connectionFactory, studyYearId, cancellationToken);
        return next is null ? NotFound(new { error = "No next study year exists." }) : Ok(next);
    }
}
