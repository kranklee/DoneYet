using System.ComponentModel.DataAnnotations;

namespace DoneYet.Api.Dtos.Groups;

public class GroupCreateDto
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Required, Range(1, int.MaxValue)]
    public int? CourseId { get; set; }

    public List<int> MemberIds { get; set; } = new();
}
