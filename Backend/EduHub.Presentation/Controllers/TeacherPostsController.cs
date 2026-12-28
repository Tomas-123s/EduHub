using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/teacher-spaces/{teacherSpaceId:long}/posts")]
[Authorize]
public class TeacherPostsController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly TeacherPostService _postService;

    public TeacherPostsController(
        DatabaseConnectionFactory connectionFactory,
        TeacherPostService postService)
    {
        _connectionFactory = connectionFactory;
        _postService = postService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<TeacherPost>>> GetPageForOwner(
        long teacherSpaceId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _postService.GetPageForOwnerAsync(
            _connectionFactory,
            teacherSpaceId,
            User.GetPersonId(),
            pageNumber,
            pageSize,
            cancellationToken));
    }

    [HttpGet("visible")]
    public async Task<ActionResult<List<TeacherPost>>> GetVisibleForStudent(
        long teacherSpaceId,
        CancellationToken cancellationToken)
    {
        return Ok(await _postService.GetVisiblePostsForStudentAsync(
            _connectionFactory,
            teacherSpaceId,
            User.GetPersonId(),
            cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        long teacherSpaceId,
        [FromBody] CreatePostRequest request,
        CancellationToken cancellationToken)
    {
        long postId = await _postService.CreatePostAsync(
            _connectionFactory,
            teacherSpaceId,
            User.GetPersonId(),
            request.Content,
            request.Audience,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { teacherPostId = postId });
    }

    [HttpPut("{teacherPostId:long}")]
    public async Task<IActionResult> Update(
        long teacherSpaceId,
        long teacherPostId,
        [FromBody] UpdatePostRequest request,
        CancellationToken cancellationToken)
    {
        bool updated = await _postService.UpdatePostAsync(
            _connectionFactory,
            teacherPostId,
            request.Content,
            request.Audience,
            User.GetPersonId(),
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Post not found." });
    }

    [HttpDelete("{teacherPostId:long}")]
    public async Task<IActionResult> Delete(
        long teacherSpaceId,
        long teacherPostId,
        CancellationToken cancellationToken)
    {
        bool deleted = await _postService.DeletePostAsync(
            _connectionFactory,
            teacherPostId,
            User.GetPersonId(),
            cancellationToken);

        return deleted ? NoContent() : NotFound(new { error = "Post not found." });
    }
}
