using AutoMapper;
using DoneYet.Api.Dtos.Auth;
using DoneYet.Api.Models;
using DoneYet.Api.Repositories;
using DoneYet.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DoneYet.Api.Controllers;

[Route("api/v1/auth")]
public class AuthController(
    IUserRepository users,
    IPasswordHasher<User> hasher,
    ITokenService tokens,
    IMapper mapper,
    ICurrentUser me) : ApiControllerBase
{
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType<AuthResponseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto, CancellationToken ct)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await users.EmailExistsAsync(email, ct)) return ConflictProblem("An account with this email already exists.");

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            Role = UserRole.Student,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = hasher.HashPassword(user, dto.Password);

        await users.AddAsync(user, ct);
        await users.SaveChangesAsync(ct);

        return StatusCode(StatusCodes.Status201Created, BuildResponse(user));
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<AuthResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(dto.Email.Trim().ToLowerInvariant(), ct);
        var result = user is null
            ? PasswordVerificationResult.Failed
            : hasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);

        if (user is null || result == PasswordVerificationResult.Failed)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Sign-in failed", detail: "Email or password is incorrect.");

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = hasher.HashPassword(user, dto.Password);
            await users.SaveChangesAsync(ct);
        }

        return Ok(BuildResponse(user));
    }

    [HttpGet("me")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDto>> Me(CancellationToken ct)
    {
        var user = await users.GetByIdAsync(me.Id, ct);
        return user is null ? NotFoundProblem("User", me.Id) : Ok(mapper.Map<UserDto>(user));
    }

    private AuthResponseDto BuildResponse(User user)
    {
        var (token, expiresAt) = tokens.CreateToken(user);
        return new AuthResponseDto { AccessToken = token, ExpiresAt = expiresAt, User = mapper.Map<UserDto>(user) };
    }
}
