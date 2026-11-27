using AutoMapper;
using DoneYet.Api.Dtos.Assignments;
using DoneYet.Api.Dtos.Common;
using DoneYet.Api.Models;
using DoneYet.Api.Repositories;
using DoneYet.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoneYet.Api.Controllers;

[Route("api/v1/assignments")]
public class AssignmentsController(
    IAssignmentRepository assignments,
    IGroupRepository groups,
    IMapper mapper,
    ICurrentUser me) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<AssignmentReadDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<AssignmentReadDto>>> GetAll(
        [FromQuery] int? groupId, [FromQuery] WorkStatus? status, CancellationToken ct) =>
        Ok(mapper.Map<List<AssignmentReadDto>>(await assignments.GetVisibleAsync(me.Id, me.IsInstructor, groupId, status, ct)));

    [HttpGet("{id:int}", Name = nameof(GetAssignmentById))]
    [ProducesResponseType<AssignmentReadDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssignmentReadDto>> GetAssignmentById(int id, CancellationToken ct)
    {
        var assignment = await assignments.FindAsync(id, ct);
        if (assignment is null || !Access.CanView(assignment.Group, me)) return NotFoundProblem("Assignment", id);
        return Ok(mapper.Map<AssignmentReadDto>(await assignments.GetDetailsAsync(id, ct)));
    }

    [HttpPost]
    [ProducesResponseType<AssignmentReadDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AssignmentReadDto>> Create(AssignmentCreateDto dto, CancellationToken ct)
    {
        var group = await groups.FindAsync(dto.GroupId!.Value, ct);
        if (group is null || !Access.CanView(group, me)) return FieldProblem("groupId", $"Group {dto.GroupId} was not found.");
        if (!Access.IsMember(group, me.Id)) return ForbiddenProblem("Only members of the group can add assignments.");

        var now = DateTime.UtcNow;
        var assignment = mapper.Map<Assignment>(dto);
        assignment.Title = assignment.Title.Trim();
        assignment.CreatedAt = now;
        assignment.UpdatedAt = now;

        await assignments.AddAsync(assignment, ct);
        await assignments.SaveChangesAsync(ct);

        var created = await assignments.GetDetailsAsync(assignment.Id, ct);
        return CreatedAtRoute(nameof(GetAssignmentById), new { id = assignment.Id }, mapper.Map<AssignmentReadDto>(created));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<AssignmentReadDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssignmentReadDto>> Replace(int id, AssignmentUpdateDto dto, CancellationToken ct)
    {
        var assignment = await assignments.FindAsync(id, ct);
        if (assignment is null || !Access.CanView(assignment.Group, me)) return NotFoundProblem("Assignment", id);
        if (!Access.IsMember(assignment.Group, me.Id)) return ForbiddenProblem("Only members of the group can edit this assignment.");

        var targetGroupId = dto.GroupId!.Value;
        if (targetGroupId != assignment.GroupId)
        {
            var target = await groups.FindAsync(targetGroupId, ct);
            if (target is null || !Access.IsMember(target, me.Id))
                return FieldProblem("groupId", "You can only move an assignment into a group you belong to.");

            // People who are not in the new group cannot keep tasks in it.
            foreach (var task in assignment.Tasks.Where(t => t.AssigneeId is not null && !Access.IsMember(target, t.AssigneeId.Value)))
                task.AssigneeId = null;
        }

        mapper.Map(dto, assignment);
        assignment.Title = assignment.Title.Trim();
        assignment.UpdatedAt = DateTime.UtcNow;
        await assignments.SaveChangesAsync(ct);

        return Ok(mapper.Map<AssignmentReadDto>(await assignments.GetDetailsAsync(id, ct)));
    }

    [HttpPatch("{id:int}")]
    [Consumes("application/json-patch+json", "application/json")]
    [ProducesResponseType<AssignmentReadDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssignmentReadDto>> Patch(int id, [FromBody] List<PatchOperationDto> patch, CancellationToken ct)
    {
        var assignment = await assignments.FindAsync(id, ct);
        if (assignment is null || !Access.CanView(assignment.Group, me)) return NotFoundProblem("Assignment", id);
        if (!Access.IsMember(assignment.Group, me.Id)) return ForbiddenProblem("Only members of the group can edit this assignment.");

        var dto = mapper.Map<AssignmentPatchDto>(assignment);
        if (!TryApplyPatch(dto, patch)) return ValidationProblem(ModelState);

        mapper.Map(dto, assignment);
        assignment.Title = assignment.Title.Trim();
        assignment.UpdatedAt = DateTime.UtcNow;
        await assignments.SaveChangesAsync(ct);

        return Ok(mapper.Map<AssignmentReadDto>(await assignments.GetDetailsAsync(id, ct)));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var assignment = await assignments.FindAsync(id, ct);
        if (assignment is null || !Access.CanView(assignment.Group, me)) return NotFoundProblem("Assignment", id);
        if (!Access.IsMember(assignment.Group, me.Id)) return ForbiddenProblem("Only members of the group can delete this assignment.");

        assignments.Remove(assignment);
        await assignments.SaveChangesAsync(ct);
        return NoContent();
    }
}
