using System.ComponentModel.DataAnnotations;

namespace DoneYet.Client.Models;

// Form models carry validation for the browser round-trip. The API validates again; its field
// errors are copied back onto these forms so the user sees them next to the right input.

public class LoginForm
{
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required, DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
    public string? ReturnUrl { get; set; }
}

public class RegisterForm
{
    [Required, StringLength(120, MinimumLength = 2), Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress] public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}

public class CourseForm
{
    public int? Id { get; set; }

    [Required, StringLength(20, MinimumLength = 2), Display(Name = "Course code")]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(150, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(30, MinimumLength = 2)]
    public string Term { get; set; } = "Winter 2027";

    [Display(Name = "Instructor")]
    public int? InstructorId { get; set; }

    public List<UserDto> Instructors { get; set; } = new();
}

public class GroupForm
{
    public int? Id { get; set; }

    [Required, StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Pick the course this group belongs to."), Display(Name = "Course")]
    public int? CourseId { get; set; }

    public List<int> MemberIds { get; set; } = new();

    public List<CourseDto> Courses { get; set; } = new();
    public List<UserDto> People { get; set; } = new();
}

public class AssignmentForm
{
    public int? Id { get; set; }

    [Required, StringLength(200, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? Description { get; set; }

    [Required, Display(Name = "Due")]
    public DateTime? DueLocal { get; set; }

    [Required(ErrorMessage = "Pick a group."), Display(Name = "Group")]
    public int? GroupId { get; set; }

    public WorkStatus Status { get; set; } = WorkStatus.ToDo;

    public List<GroupDto> Groups { get; set; } = new();
}

public class TaskForm
{
    public int? Id { get; set; }

    [Required, StringLength(200, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Notes { get; set; }

    [Display(Name = "Due")]
    public DateTime? DueLocal { get; set; }

    [Required] public int AssignmentId { get; set; }

    [Display(Name = "Who's doing it")]
    public int? AssigneeId { get; set; }

    public WorkStatus Status { get; set; } = WorkStatus.ToDo;

    public AssignmentDto? Assignment { get; set; }
    public List<GroupMemberDto> Members { get; set; } = new();
}
