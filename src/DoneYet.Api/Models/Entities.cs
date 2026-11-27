namespace DoneYet.Api.Models;

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Student;
    public DateTime CreatedAt { get; set; }

    public ICollection<GroupMember> Memberships { get; set; } = new List<GroupMember>();
}

public class Course
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;   // e.g. COMP306
    public string Title { get; set; } = string.Empty;
    public string Term { get; set; } = string.Empty;   // e.g. Fall 2026

    public int? InstructorId { get; set; }
    public User? Instructor { get; set; }

    public int CreatedById { get; set; }
    public User CreatedBy { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public ICollection<Group> Groups { get; set; } = new List<Group>();
}

public class Group
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public int OwnerId { get; set; }
    public User Owner { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public ICollection<GroupMember> Members { get; set; } = new List<GroupMember>();
    public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
}

public class GroupMember
{
    public int GroupId { get; set; }
    public Group Group { get; set; } = null!;

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public DateTime JoinedAt { get; set; }
}

public class Assignment
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime DueAt { get; set; }
    public WorkStatus Status { get; set; } = WorkStatus.ToDo;

    public int GroupId { get; set; }
    public Group Group { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}

public class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public WorkStatus Status { get; set; } = WorkStatus.ToDo;
    public DateTime? DueAt { get; set; }

    public int AssignmentId { get; set; }
    public Assignment Assignment { get; set; } = null!;

    public int? AssigneeId { get; set; }
    public User? Assignee { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
