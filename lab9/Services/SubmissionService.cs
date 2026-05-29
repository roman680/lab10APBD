using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using UniversityTasksDbFirstApi.Data;
using UniversityTasksDbFirstApi.DTOs;
using UniversityTasksDbFirstApi.Models;

namespace UniversityTasksDbFirstApi.Services;

public sealed class SubmissionService
{
    private readonly UniversityTasksDbContext _context;

    public SubmissionService(UniversityTasksDbContext context)
    {
        _context = context;
    }

    public async Task<SubmissionServiceResult<SubmissionDto>> CreateSubmissionAsync(CreateSubmissionDto dto)
    {
        var student = await _context.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.StudentId == dto.StudentId);

        if (student is null)
        {
            return SubmissionServiceResult<SubmissionDto>.NotFound("Student not found.");
        }

        if (!student.IsActive)
        {
            return SubmissionServiceResult<SubmissionDto>.BadRequest("Student is not active.");
        }

        var assignment = await _context.Assignments
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AssignmentId == dto.AssignmentId);

        if (assignment is null)
        {
            return SubmissionServiceResult<SubmissionDto>.NotFound("Assignment not found.");
        }

        if (!assignment.IsPublished)
        {
            return SubmissionServiceResult<SubmissionDto>.BadRequest("Assignment is not published.");
        }

        if (string.IsNullOrWhiteSpace(dto.RepositoryUrl))
        {
            return SubmissionServiceResult<SubmissionDto>.BadRequest("Repository URL cannot be blank.");
        }

        var repositoryUrl = dto.RepositoryUrl.Trim();
        if (!repositoryUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return SubmissionServiceResult<SubmissionDto>.BadRequest("Repository URL must start with https://.");
        }

        var hasValidEnrollment = await _context.Enrollments
            .AsNoTracking()
            .AnyAsync(e =>
                e.StudentId == dto.StudentId &&
                e.CourseId == assignment.CourseId &&
                (e.Status == "Active" || e.Status == "Completed"));

        if (!hasValidEnrollment)
        {
            return SubmissionServiceResult<SubmissionDto>.BadRequest("Student is not actively or previously enrolled in this course.");
        }

        var duplicateExists = await _context.Submissions
            .AsNoTracking()
            .AnyAsync(s => s.StudentId == dto.StudentId && s.AssignmentId == dto.AssignmentId);

        if (duplicateExists)
        {
            return SubmissionServiceResult<SubmissionDto>.Conflict("This student has already submitted this assignment.");
        }

        var now = DateTime.UtcNow;
        var submission = new Submission
        {
            AssignmentId = dto.AssignmentId,
            StudentId = dto.StudentId,
            RepositoryUrl = repositoryUrl,
            SubmittedAt = now,
            Score = null,
            Feedback = null,
            Status = assignment.IsOverdue(now) ? "Late" : "Submitted"
        };

        _context.Submissions.Add(submission);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return SubmissionServiceResult<SubmissionDto>.Conflict("This student has already submitted this assignment.");
        }

        var created = await GetSubmissionDtoAsync(submission.SubmissionId);
        return SubmissionServiceResult<SubmissionDto>.Created(created!);
    }

    public async Task<SubmissionServiceResult<SubmissionDto>> GradeSubmissionAsync(int idSubmission, GradeSubmissionDto dto)
    {
        var submission = await _context.Submissions
            .Include(s => s.Assignment)
            .FirstOrDefaultAsync(s => s.SubmissionId == idSubmission);

        if (submission is null)
        {
            return SubmissionServiceResult<SubmissionDto>.NotFound("Submission not found.");
        }

        if (dto.Score < 0)
        {
            return SubmissionServiceResult<SubmissionDto>.BadRequest("Score cannot be lower than 0.");
        }

        if (dto.Score > submission.Assignment.MaxPoints)
        {
            return SubmissionServiceResult<SubmissionDto>.BadRequest("Score cannot be higher than assignment max points.");
        }

        submission.Score = dto.Score;
        submission.Feedback = dto.Feedback;
        submission.Status = "Graded";

        await _context.SaveChangesAsync();

        var updated = await GetSubmissionDtoAsync(submission.SubmissionId);
        return SubmissionServiceResult<SubmissionDto>.Ok(updated!);
    }

    public async Task<SubmissionServiceResult<object>> DeleteSubmissionAsync(int idSubmission)
    {
        var submission = await _context.Submissions
            .FirstOrDefaultAsync(s => s.SubmissionId == idSubmission);

        if (submission is null)
        {
            return SubmissionServiceResult<object>.NotFound("Submission not found.");
        }

        if (string.Equals(submission.Status, "Graded", StringComparison.OrdinalIgnoreCase))
        {
            return SubmissionServiceResult<object>.BadRequest("Graded submissions cannot be deleted.");
        }

        _context.Submissions.Remove(submission);
        await _context.SaveChangesAsync();

        return SubmissionServiceResult<object>.NoContent();
    }

    private Task<SubmissionDto?> GetSubmissionDtoAsync(int submissionId)
    {
        return _context.Submissions
            .AsNoTracking()
            .Where(s => s.SubmissionId == submissionId)
            .Select(s => new SubmissionDto
            {
                SubmissionId = s.SubmissionId,
                Student = new SubmissionStudentDto
                {
                    StudentId = s.Student.StudentId,
                    IndexNumber = s.Student.IndexNumber,
                    FullName = s.Student.FirstName + " " + s.Student.LastName
                },
                Assignment = new SubmissionAssignmentDto
                {
                    AssignmentId = s.Assignment.AssignmentId,
                    Title = s.Assignment.Title,
                    MaxPoints = s.Assignment.MaxPoints,
                    CourseId = s.Assignment.Course.CourseId,
                    CourseCode = s.Assignment.Course.Code,
                    CourseName = s.Assignment.Course.Name
                },
                RepositoryUrl = s.RepositoryUrl,
                Status = s.Status,
                Score = s.Score,
                Feedback = s.Feedback
            })
            .FirstOrDefaultAsync();
    }
}

public sealed record SubmissionServiceResult<T>(int StatusCode, T? Value = default, string? Error = null)
{
    public static SubmissionServiceResult<T> Ok(T value)
    {
        return new SubmissionServiceResult<T>(StatusCodes.Status200OK, value);
    }

    public static SubmissionServiceResult<T> Created(T value)
    {
        return new SubmissionServiceResult<T>(StatusCodes.Status201Created, value);
    }

    public static SubmissionServiceResult<T> NoContent()
    {
        return new SubmissionServiceResult<T>(StatusCodes.Status204NoContent);
    }

    public static SubmissionServiceResult<T> BadRequest(string error)
    {
        return new SubmissionServiceResult<T>(StatusCodes.Status400BadRequest, default, error);
    }

    public static SubmissionServiceResult<T> NotFound(string error)
    {
        return new SubmissionServiceResult<T>(StatusCodes.Status404NotFound, default, error);
    }

    public static SubmissionServiceResult<T> Conflict(string error)
    {
        return new SubmissionServiceResult<T>(StatusCodes.Status409Conflict, default, error);
    }
}
