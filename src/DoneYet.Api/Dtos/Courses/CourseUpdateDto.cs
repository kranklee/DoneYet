using System.ComponentModel.DataAnnotations;

namespace DoneYet.Api.Dtos.Courses;

public class CourseUpdateDto
{
    [Required, StringLength(20, MinimumLength = 2)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(150, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(30, MinimumLength = 2)]
    public string Term { get; set; } = string.Empty;

    public int? InstructorId { get; set; }
}
