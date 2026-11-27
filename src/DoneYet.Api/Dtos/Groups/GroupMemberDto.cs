using System.ComponentModel.DataAnnotations;
using DoneYet.Api.Models;

namespace DoneYet.Api.Dtos.Groups;

public class GroupMemberDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public DateTime JoinedAt { get; set; }
}

public class AddMemberDto
{
    [Required, Range(1, int.MaxValue)]
    public int? UserId { get; set; }
}
