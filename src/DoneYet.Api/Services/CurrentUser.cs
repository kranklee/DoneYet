using System.Security.Claims;
using DoneYet.Api.Models;

namespace DoneYet.Api.Services;

public interface ICurrentUser
{
    int Id { get; }
    UserRole Role { get; }
    bool IsInstructor { get; }
}

public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal Principal =>
        accessor.HttpContext?.User ?? throw new InvalidOperationException("There is no HTTP context.");

    public int Id =>
        int.TryParse(Principal.FindFirstValue(TokenService.ClaimSubject), out var id)
            ? id
            : throw new UnauthorizedAccessException("The token has no valid subject claim.");

    public UserRole Role =>
        Enum.TryParse<UserRole>(Principal.FindFirstValue(TokenService.ClaimRole), out var role) ? role : UserRole.Student;

    public bool IsInstructor => Role == UserRole.Instructor;
}
