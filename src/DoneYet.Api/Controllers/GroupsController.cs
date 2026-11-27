using AutoMapper;
using DoneYet.Api.Dtos.Common;
using DoneYet.Api.Dtos.Groups;
using DoneYet.Api.Models;
using DoneYet.Api.Repositories;
using DoneYet.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoneYet.Api.Controllers;

[Route("api/v1/groups")]
public class GroupsController(
    IGroupRepository groups,
    ICourseRepository courses,
    IUserRepository users,
    IMapper mapper,
    ICurrentUser me) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<GroupReadDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<GroupReadDto>>> GetAll([FromQuery] int? courseId, CancellationToken ct) =>
        Ok(mapper.Map<List<GroupReadDto>>(await groups.GetVisibleAsync(me.Id, me.IsInstructor, courseId, ct)));

    [HttpGet("{id:int}", Name = nameof(GetGroupById))]
    [ProducesResponseType<GroupReadDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupReadDto>> GetGroupById(int id, CancellationToken ct)
    {
        var group = await groups.GetDetailsAsync(id, ct);
        if (group is null || !Access.CanView(group, me)) return NotFoundProblem("Group", id);
        return Ok(mapper.Map<GroupReadDto>(group));
    }

    [HttpPost]
    [ProducesResponseType<GroupReadDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GroupReadDto>> Create(GroupCreateDto dto, CancellationToken ct)
    {
        if (!await courses.ExistsAsync(dto.CourseId!.Value, ct))
            return FieldProblem("courseId", $"Course {dto.CourseId} does not exist.");

        var extraIds = dto.MemberIds.Where(id => id != me.Id).Distinct().ToList();
        var foundIds = await users.ExistingIdsAsync(extraIds, ct);
        var missing = extraIds.Except(foundIds).ToList();
        if (missing.Count > 0)
            return FieldProblem("memberIds", $"Unknown user id(s): {string.Join(", ", missing)}.");

        var now = DateTime.UtcNow;
        var group = mapper.Map<Group>(dto);
        group.Name = group.Name.Trim();
        group.OwnerId = me.Id;
        group.CreatedAt = now;
        group.Members.Add(new GroupMember { UserId = me.Id, JoinedAt = now });
        foreach (var userId in extraIds)
            group.Members.Add(new GroupMember { UserId = userId, JoinedAt = now });

        await groups.AddAsync(group, ct);
        await groups.SaveChangesAsync(ct);

        var created = await groups.GetDetailsAsync(group.Id, ct);
        return CreatedAtRoute(nameof(GetGroupById), new { id = group.Id }, mapper.Map<GroupReadDto>(created));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<GroupReadDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupReadDto>> Replace(int id, GroupUpdateDto dto, CancellationToken ct)
    {
        var group = await groups.FindAsync(id, ct);
        if (group is null || !Access.CanView(group, me)) return NotFoundProblem("Group", id);
        if (!Access.IsOwner(group, me)) return ForbiddenProblem("Only the group owner can edit this group.");

        if (!await courses.ExistsAsync(dto.CourseId!.Value, ct))
            return FieldProblem("courseId", $"Course {dto.CourseId} does not exist.");

        mapper.Map(dto, group);
        group.Name = group.Name.Trim();
        await groups.SaveChangesAsync(ct);

        return Ok(mapper.Map<GroupReadDto>(await groups.GetDetailsAsync(id, ct)));
    }

    [HttpPatch("{id:int}")]
    [Consumes("application/json-patch+json", "application/json")]
    [ProducesResponseType<GroupReadDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupReadDto>> Patch(int id, [FromBody] List<PatchOperationDto> patch, CancellationToken ct)
    {
        var group = await groups.FindAsync(id, ct);
        if (group is null || !Access.CanView(group, me)) return NotFoundProblem("Group", id);
        if (!Access.IsOwner(group, me)) return ForbiddenProblem("Only the group owner can edit this group.");

        var dto = mapper.Map<GroupPatchDto>(group);
        if (!TryApplyPatch(dto, patch)) return ValidationProblem(ModelState);

        mapper.Map(dto, group);
        group.Name = group.Name.Trim();
        await groups.SaveChangesAsync(ct);

        return Ok(mapper.Map<GroupReadDto>(await groups.GetDetailsAsync(id, ct)));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var group = await groups.FindAsync(id, ct);
        if (group is null || !Access.CanView(group, me)) return NotFoundProblem("Group", id);
        if (!Access.IsOwner(group, me)) return ForbiddenProblem("Only the group owner can delete this group.");

        groups.Remove(group);
        await groups.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("{id:int}/members")]
    [ProducesResponseType<GroupReadDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GroupReadDto>> AddMember(int id, AddMemberDto dto, CancellationToken ct)
    {
        var group = await groups.FindAsync(id, ct);
        if (group is null || !Access.CanView(group, me)) return NotFoundProblem("Group", id);
        if (!Access.IsOwner(group, me)) return ForbiddenProblem("Only the group owner can add members.");

        var userId = dto.UserId!.Value;
        if (await users.GetByIdAsync(userId, ct) is null) return FieldProblem("userId", $"User {userId} does not exist.");
        if (Access.IsMember(group, userId)) return ConflictProblem($"User {userId} is already in this group.");

        groups.AddMember(new GroupMember { GroupId = id, UserId = userId, JoinedAt = DateTime.UtcNow });
        await groups.SaveChangesAsync(ct);

        return Ok(mapper.Map<GroupReadDto>(await groups.GetDetailsAsync(id, ct)));
    }

    [HttpDelete("{id:int}/members/{userId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveMember(int id, int userId, CancellationToken ct)
    {
        var group = await groups.FindAsync(id, ct);
        if (group is null || !Access.CanView(group, me)) return NotFoundProblem("Group", id);
        if (!Access.IsOwner(group, me) && userId != me.Id)
            return ForbiddenProblem("Only the group owner can remove other members.");
        if (userId == group.OwnerId)
            return FieldProblem("userId", "The owner cannot leave their own group. Delete the group instead.");

        var member = group.Members.FirstOrDefault(m => m.UserId == userId);
        if (member is null) return NotFoundProblem("Member", userId);

        await groups.UnassignTasksAsync(id, userId, ct);
        groups.RemoveMember(member);
        await groups.SaveChangesAsync(ct);
        return NoContent();
    }
}
