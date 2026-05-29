namespace UniversityTasksDbFirstApi.DTOs;

public sealed class CreateSubmissionDto
{
    public int AssignmentId { get; set; }
    public int StudentId { get; set; }
    public string? RepositoryUrl { get; set; }
}
