using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace DoneYet.Api.Dtos.Common;

public class PatchOperationDto
{
    [Required]
    public string Op { get; set; } = string.Empty;

    [Required]
    public string Path { get; set; } = string.Empty;

    public JsonElement? Value { get; set; }

    public string? From { get; set; }
}
