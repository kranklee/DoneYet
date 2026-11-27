using System.ComponentModel.DataAnnotations;
using DoneYet.Api.Models;

namespace DoneYet.Api.Dtos.Assignments;

public class AssignmentPatchDto
{
    [Required, StringLength(200, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? Description { get; set; }

    public DateTime DueAt { get; set; }

    [EnumDataType(typeof(WorkStatus))]
    public WorkStatus Status { get; set; }
}
