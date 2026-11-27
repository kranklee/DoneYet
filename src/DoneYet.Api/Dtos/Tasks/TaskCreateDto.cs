using System.ComponentModel.DataAnnotations;
using DoneYet.Api.Models;

namespace DoneYet.Api.Dtos.Tasks;

public class TaskCreateDto
{
    [Required, StringLength(200, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Notes { get; set; }

    public DateTime? DueAt { get; set; }

    [Required, Range(1, int.MaxValue)]
    public int? AssignmentId { get; set; }

    public int? AssigneeId { get; set; }

    [EnumDataType(typeof(WorkStatus))]
    public WorkStatus Status { get; set; } = WorkStatus.ToDo;
}
