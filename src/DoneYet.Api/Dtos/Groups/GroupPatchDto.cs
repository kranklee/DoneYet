using System.ComponentModel.DataAnnotations;

namespace DoneYet.Api.Dtos.Groups;

public class GroupPatchDto
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }
}
