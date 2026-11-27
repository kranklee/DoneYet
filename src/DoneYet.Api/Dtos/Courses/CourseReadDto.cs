namespace DoneYet.Api.Dtos.Courses;

public class CourseReadDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Term { get; set; } = string.Empty;
    public int? InstructorId { get; set; }
    public string? InstructorName { get; set; }
    public int CreatedById { get; set; }
    public int GroupCount { get; set; }
    public DateTime CreatedAt { get; set; }
}
