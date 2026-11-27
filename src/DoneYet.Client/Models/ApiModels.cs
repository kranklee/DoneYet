using System.Text.Json.Serialization;

namespace DoneYet.Client.Models;

// Shapes returned by the DoneYet? API. They mirror the API's *ReadDto classes but live here,
// because a real client only knows the published contract, not the server's code.

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum WorkStatus { ToDo, InProgress, Completed }

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum UserRole { Student, Instructor }

public record UserDto(int Id, string FullName, string Email, UserRole Role);

public record AuthResponse(string AccessToken, DateTime ExpiresAt, UserDto User);

public record CourseDto(
    int Id, string Code, string Title, string Term,
    int? InstructorId, string? InstructorName, int CreatedById, int GroupCount, DateTime CreatedAt);

public record GroupMemberDto(int UserId, string FullName, string Email, UserRole Role, DateTime JoinedAt);

public record GroupDto(
    int Id, string Name, string? Description, int CourseId, string CourseCode, string CourseTitle,
    int OwnerId, string OwnerName, int AssignmentCount, DateTime CreatedAt, List<GroupMemberDto> Members);

public record AssignmentDto(
    int Id, string Title, string? Description, DateTime DueAt, WorkStatus Status,
    int GroupId, string GroupName, int CourseId, string CourseCode,
    int TaskCount, int CompletedTaskCount, DateTime CreatedAt, DateTime UpdatedAt);

public record TaskDto(
    int Id, string Title, string? Notes, WorkStatus Status, DateTime? DueAt,
    int AssignmentId, string AssignmentTitle, int GroupId,
    int? AssigneeId, string? AssigneeName, DateTime CreatedAt, DateTime UpdatedAt);

public record PatchOp(string Op, string Path, object? Value = null)
{
    public static PatchOp Replace(string field, object? value) => new("replace", "/" + field, value);
}

// ---------- Request bodies ----------

public record CourseWrite(string Code, string Title, string Term, int? InstructorId);
public record GroupCreate(string Name, string? Description, int CourseId, List<int> MemberIds);
public record GroupUpdate(string Name, string? Description, int CourseId);
public record AddMember(int UserId);
public record AssignmentCreate(string Title, string? Description, DateTime DueAt, int GroupId, WorkStatus Status);
public record AssignmentUpdate(string Title, string? Description, DateTime DueAt, WorkStatus Status, int GroupId);
public record TaskCreate(string Title, string? Notes, DateTime? DueAt, int AssignmentId, int? AssigneeId, WorkStatus Status);
public record TaskUpdate(string Title, string? Notes, WorkStatus Status, DateTime? DueAt, int AssignmentId, int? AssigneeId);
public record LoginRequest(string Email, string Password);
public record RegisterRequest(string FullName, string Email, string Password);

public static class StatusText
{
    public static string Stamp(WorkStatus s) => s switch
    {
        WorkStatus.Completed => "Done",
        WorkStatus.InProgress => "On it",
        _ => "Not yet"
    };

    public static string Plain(WorkStatus s) => s switch
    {
        WorkStatus.Completed => "Completed",
        WorkStatus.InProgress => "In progress",
        _ => "To do"
    };

    public static WorkStatus Next(WorkStatus s) => s switch
    {
        WorkStatus.ToDo => WorkStatus.InProgress,
        WorkStatus.InProgress => WorkStatus.Completed,
        _ => WorkStatus.ToDo
    };

    public static string Css(WorkStatus s) => s switch
    {
        WorkStatus.Completed => "done",
        WorkStatus.InProgress => "doing",
        _ => "todo"
    };
}
