using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using UniversityTasksDbFirstApi.DTOs;
using UniversityTasksDbFirstApi.Services;

namespace UniversityTasksDbFirstApi.Controllers;

[ApiController]
[Route("api/submissions")]
public sealed class SubmissionsController : ControllerBase
{
    private readonly SubmissionService _submissionService;

    public SubmissionsController(SubmissionService submissionService)
    {
        _submissionService = submissionService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(SubmissionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(string), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmissionDto>> CreateSubmission([FromBody] CreateSubmissionDto dto)
    {
        if (dto is null)
        {
            return BadRequest("Request body is required.");
        }

        var result = await _submissionService.CreateSubmissionAsync(dto);

        if (result.StatusCode == StatusCodes.Status201Created)
        {
            return Created($"/api/submissions/{result.Value!.SubmissionId}", result.Value);
        }

        return ToActionResult(result);
    }

    [HttpPut("{idSubmission:int}/grade")]
    [ProducesResponseType(typeof(SubmissionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubmissionDto>> GradeSubmission(
        int idSubmission,
        [FromBody] GradeSubmissionDto dto)
    {
        if (dto is null)
        {
            return BadRequest("Request body is required.");
        }

        var result = await _submissionService.GradeSubmissionAsync(idSubmission, dto);
        return ToActionResult(result);
    }

    [HttpDelete("{idSubmission:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSubmission(int idSubmission)
    {
        var result = await _submissionService.DeleteSubmissionAsync(idSubmission);
        return ToActionResult(result);
    }

    private ActionResult<T> ToActionResult<T>(SubmissionServiceResult<T> result)
    {
        return result.StatusCode switch
        {
            StatusCodes.Status200OK => Ok(result.Value),
            StatusCodes.Status400BadRequest => BadRequest(result.Error),
            StatusCodes.Status404NotFound => NotFound(result.Error),
            StatusCodes.Status409Conflict => Conflict(result.Error),
            _ => StatusCode(result.StatusCode, result.Error)
        };
    }

    private IActionResult ToActionResult(SubmissionServiceResult<object> result)
    {
        return result.StatusCode switch
        {
            StatusCodes.Status204NoContent => NoContent(),
            StatusCodes.Status400BadRequest => BadRequest(result.Error),
            StatusCodes.Status404NotFound => NotFound(result.Error),
            StatusCodes.Status409Conflict => Conflict(result.Error),
            _ => StatusCode(result.StatusCode, result.Error)
        };
    }
}
