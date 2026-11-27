using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DoneYet.Client.Models;

namespace DoneYet.Client.Services;

public class DoneYetApi(HttpClient http)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    // ---------- Auth ----------
    public Task<AuthResponse> LoginAsync(LoginRequest body) => SendAsync<AuthResponse>(HttpMethod.Post, "api/v1/auth/login", body);
    public Task<AuthResponse> RegisterAsync(RegisterRequest body) => SendAsync<AuthResponse>(HttpMethod.Post, "api/v1/auth/register", body);

    // ---------- Users (read-only directory) ----------
    public Task<List<UserDto>> GetUsersAsync(UserRole? role = null) =>
        SendAsync<List<UserDto>>(HttpMethod.Get, "api/v1/users" + Query(("role", role?.ToString())));

    // ---------- Courses ----------
    public Task<List<CourseDto>> GetCoursesAsync() => SendAsync<List<CourseDto>>(HttpMethod.Get, "api/v1/courses");
    public Task<CourseDto> GetCourseAsync(int id) => SendAsync<CourseDto>(HttpMethod.Get, $"api/v1/courses/{id}");
    public Task<CourseDto> CreateCourseAsync(CourseWrite body) => SendAsync<CourseDto>(HttpMethod.Post, "api/v1/courses", body);
    public Task<CourseDto> ReplaceCourseAsync(int id, CourseWrite body) => SendAsync<CourseDto>(HttpMethod.Put, $"api/v1/courses/{id}", body);
    public Task<CourseDto> PatchCourseAsync(int id, params PatchOp[] ops) => PatchAsync<CourseDto>($"api/v1/courses/{id}", ops);
    public Task DeleteCourseAsync(int id) => SendAsync<object>(HttpMethod.Delete, $"api/v1/courses/{id}");

    // ---------- Groups ----------
    public Task<List<GroupDto>> GetGroupsAsync(int? courseId = null) =>
        SendAsync<List<GroupDto>>(HttpMethod.Get, "api/v1/groups" + Query(("courseId", courseId?.ToString())));
    public Task<GroupDto> GetGroupAsync(int id) => SendAsync<GroupDto>(HttpMethod.Get, $"api/v1/groups/{id}");
    public Task<GroupDto> CreateGroupAsync(GroupCreate body) => SendAsync<GroupDto>(HttpMethod.Post, "api/v1/groups", body);
    public Task<GroupDto> ReplaceGroupAsync(int id, GroupUpdate body) => SendAsync<GroupDto>(HttpMethod.Put, $"api/v1/groups/{id}", body);
    public Task<GroupDto> PatchGroupAsync(int id, params PatchOp[] ops) => PatchAsync<GroupDto>($"api/v1/groups/{id}", ops);
    public Task DeleteGroupAsync(int id) => SendAsync<object>(HttpMethod.Delete, $"api/v1/groups/{id}");
    public Task<GroupDto> AddMemberAsync(int groupId, int userId) => SendAsync<GroupDto>(HttpMethod.Post, $"api/v1/groups/{groupId}/members", new AddMember(userId));
    public Task RemoveMemberAsync(int groupId, int userId) => SendAsync<object>(HttpMethod.Delete, $"api/v1/groups/{groupId}/members/{userId}");

    // ---------- Assignments ----------
    public Task<List<AssignmentDto>> GetAssignmentsAsync(int? groupId = null, WorkStatus? status = null) =>
        SendAsync<List<AssignmentDto>>(HttpMethod.Get, "api/v1/assignments" + Query(("groupId", groupId?.ToString()), ("status", status?.ToString())));
    public Task<AssignmentDto> GetAssignmentAsync(int id) => SendAsync<AssignmentDto>(HttpMethod.Get, $"api/v1/assignments/{id}");
    public Task<AssignmentDto> CreateAssignmentAsync(AssignmentCreate body) => SendAsync<AssignmentDto>(HttpMethod.Post, "api/v1/assignments", body);
    public Task<AssignmentDto> ReplaceAssignmentAsync(int id, AssignmentUpdate body) => SendAsync<AssignmentDto>(HttpMethod.Put, $"api/v1/assignments/{id}", body);
    public Task<AssignmentDto> PatchAssignmentAsync(int id, params PatchOp[] ops) => PatchAsync<AssignmentDto>($"api/v1/assignments/{id}", ops);
    public Task DeleteAssignmentAsync(int id) => SendAsync<object>(HttpMethod.Delete, $"api/v1/assignments/{id}");

    // ---------- Tasks ----------
    public Task<List<TaskDto>> GetTasksAsync(int? assignmentId = null, bool mine = false, WorkStatus? status = null) =>
        SendAsync<List<TaskDto>>(HttpMethod.Get, "api/v1/tasks" + Query(
            ("assignmentId", assignmentId?.ToString()), ("mine", mine ? "true" : null), ("status", status?.ToString())));
    public Task<TaskDto> GetTaskAsync(int id) => SendAsync<TaskDto>(HttpMethod.Get, $"api/v1/tasks/{id}");
    public Task<TaskDto> CreateTaskAsync(TaskCreate body) => SendAsync<TaskDto>(HttpMethod.Post, "api/v1/tasks", body);
    public Task<TaskDto> ReplaceTaskAsync(int id, TaskUpdate body) => SendAsync<TaskDto>(HttpMethod.Put, $"api/v1/tasks/{id}", body);
    public Task<TaskDto> PatchTaskAsync(int id, params PatchOp[] ops) => PatchAsync<TaskDto>($"api/v1/tasks/{id}", ops);
    public Task DeleteTaskAsync(int id) => SendAsync<object>(HttpMethod.Delete, $"api/v1/tasks/{id}");

    // ---------- Plumbing ----------

    private Task<T> PatchAsync<T>(string url, PatchOp[] ops)
    {
        var content = new StringContent(JsonSerializer.Serialize(ops, Json), Encoding.UTF8, "application/json-patch+json");
        return SendAsync<T>(HttpMethod.Patch, url, content: content);
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string url, object? body = null, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Content = content ?? (body is null ? null : JsonContent.Create(body, body.GetType(), options: Json));

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request);
        }
        catch (HttpRequestException ex)
        {
            throw new ApiException(HttpStatusCode.ServiceUnavailable, "The API can't be reached",
                $"No response from {http.BaseAddress}. Check that the API is running and Api:BaseUrl is right. ({ex.Message})");
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode) throw await ApiException.FromResponseAsync(response);
            if (response.StatusCode == HttpStatusCode.NoContent || typeof(T) == typeof(object)) return default!;
            return (await response.Content.ReadFromJsonAsync<T>(Json))!;
        }
    }

    private static string Query(params (string Key, string? Value)[] pairs)
    {
        var parts = pairs.Where(p => !string.IsNullOrEmpty(p.Value))
                         .Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value!)}")
                         .ToList();
        return parts.Count == 0 ? string.Empty : "?" + string.Join("&", parts);
    }
}
