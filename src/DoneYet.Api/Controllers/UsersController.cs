using AutoMapper;
using DoneYet.Api.Dtos.Auth;
using DoneYet.Api.Models;
using DoneYet.Api.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace DoneYet.Api.Controllers;

[Route("api/v1/users")]
public class UsersController(IUserRepository users, IMapper mapper) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<UserDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<UserDto>>> GetAll([FromQuery] string? search, [FromQuery] UserRole? role, CancellationToken ct) =>
        Ok(mapper.Map<List<UserDto>>(await users.SearchAsync(search, role, ct)));

    [HttpGet("{id:int}")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> GetUserById(int id, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(id, ct);
        return user is null ? NotFoundProblem("User", id) : Ok(mapper.Map<UserDto>(user));
    }
}
