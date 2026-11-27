using System.ComponentModel.DataAnnotations;
using DoneYet.Api.Models;

namespace DoneYet.Api.Dtos.Assignments;

public class AssignmentCreateDto
{
    [Required, StringLength(200, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? Description { get; set; }

    [Required]
    public DateTime? DueAt { get; set; }

    [Required, Range(1, int.MaxValue)]
    public int? GroupId { get; set; }

    [EnumDataType(typeof(WorkStatus))]
    public WorkStatus Status { get; set; } = WorkStatus.ToDo;
}
