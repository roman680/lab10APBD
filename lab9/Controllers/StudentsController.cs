using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityTasksDbFirstApi.Data;
using UniversityTasksDbFirstApi.DTOs;

namespace UniversityTasksDbFirstApi.Controllers;

[ApiController]
[Route("api/students")]
public sealed class StudentsController : ControllerBase
{
    private readonly UniversityTasksDbContext _context;

    public StudentsController(UniversityTasksDbContext context)
    {
        _context = context;
    }

    [HttpGet("{idStudent:int}/dashboard")]
    [ProducesResponseType(typeof(StudentDashboardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentDashboardDto>> GetDashboard(int idStudent)
    {
        var dashboard = await _context.Students
            .AsNoTracking()
            .Where(s => s.StudentId == idStudent)
            .Select(s => new StudentDashboardDto
            {
                StudentId = s.StudentId,
                IndexNumber = s.IndexNumber,
                FullName = s.FirstName + " " + s.LastName,
                IsActive = s.IsActive,
                Enrollments = s.Enrollments
                    .OrderBy(e => e.Course.Code)
                    .Select(e => new StudentEnrollmentDto
                    {
                        EnrollmentId = e.EnrollmentId,
                        CourseId = e.Course.CourseId,
                        CourseCode = e.Course.Code,
                        CourseName = e.Course.Name,
                        Credits = e.Course.Credits,
                        EnrolledAt = e.EnrolledAt,
                        Status = e.Status
                    })
                    .ToList(),
                Submissions = s.Submissions
                    .OrderByDescending(sub => sub.SubmittedAt)
                    .Select(sub => new StudentSubmissionDto
                    {
                        SubmissionId = sub.SubmissionId,
                        AssignmentId = sub.Assignment.AssignmentId,
                        AssignmentTitle = sub.Assignment.Title,
                        CourseId = sub.Assignment.Course.CourseId,
                        CourseCode = sub.Assignment.Course.Code,
                        CourseName = sub.Assignment.Course.Name,
                        RepositoryUrl = sub.RepositoryUrl,
                        SubmittedAt = sub.SubmittedAt,
                        Status = sub.Status,
                        Score = sub.Score,
                        Feedback = sub.Feedback
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (dashboard is null)
        {
            return NotFound("Student not found.");
        }

        return Ok(dashboard);
    }
}
