using AutoMapper;
using DoneYet.Api.Dtos.Common;
using DoneYet.Api.Dtos.Tasks;
using DoneYet.Api.Models;
using DoneYet.Api.Repositories;
using DoneYet.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoneYet.Api.Controllers;

[Route("api/v1/tasks")]
public class TasksController(
    ITaskRepository tasks,
    IAssignmentRepository assignments,
    IMapper mapper,
    ICurrentUser me) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<TaskReadDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TaskReadDto>>> GetAll(
        [FromQuery] int? assignmentId, [FromQuery] int? assigneeId, [FromQuery] WorkStatus? status,
        [FromQuery] bool mine = false, CancellationToken ct = default)
    {
        if (mine) assigneeId = me.Id;
        var result = await tasks.GetVisibleAsync(me.Id, me.IsInstructor, assignmentId, assigneeId, status, ct);
        return Ok(mapper.Map<List<TaskReadDto>>(result));
    }

    [HttpGet("{id:int}", Name = nameof(GetTaskById))]
    [ProducesResponseType<TaskReadDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskReadDto>> GetTaskById(int id, CancellationToken ct)
    {
        var task = await tasks.FindAsync(id, ct);
        if (task is null || !Access.CanView(task.Assignment.Group, me)) return NotFoundProblem("Task", id);
        return Ok(mapper.Map<TaskReadDto>(await tasks.GetDetailsAsync(id, ct)));
    }

    [HttpPost]
    [ProducesResponseType<TaskReadDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<TaskReadDto>> Create(TaskCreateDto dto, CancellationToken ct)
    {
        var assignment = await assignments.FindAsync(dto.AssignmentId!.Value, ct);
        if (assignment is null || !Access.CanView(assignment.Group, me))
            return FieldProblem("assignmentId", $"Assignment {dto.AssignmentId} was not found.");
        if (!Access.IsMember(assignment.Group, me.Id)) return ForbiddenProblem("Only members of the group can add tasks.");
        if (dto.AssigneeId is not null && !Access.IsMember(assignment.Group, dto.AssigneeId.Value))
            return FieldProblem("assigneeId", "The assignee must be a member of the assignment's group.");

        var now = DateTime.UtcNow;
        var task = mapper.Map<TaskItem>(dto);
        task.Title = task.Title.Trim();
        task.CreatedAt = now;
        task.UpdatedAt = now;

        await tasks.AddAsync(task, ct);
        await tasks.SaveChangesAsync(ct);

        var created = await tasks.GetDetailsAsync(task.Id, ct);
        return CreatedAtRoute(nameof(GetTaskById), new { id = task.Id }, mapper.Map<TaskReadDto>(created));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<TaskReadDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskReadDto>> Replace(int id, TaskUpdateDto dto, CancellationToken ct)
    {
        var task = await tasks.FindAsync(id, ct);
        if (task is null || !Access.CanView(task.Assignment.Group, me)) return NotFoundProblem("Task", id);
        if (!Access.IsMember(task.Assignment.Group, me.Id)) return ForbiddenProblem("Only members of the group can edit this task.");

        var targetGroup = task.Assignment.Group;
        if (dto.AssignmentId!.Value != task.AssignmentId)
        {
            var target = await assignments.FindAsync(dto.AssignmentId.Value, ct);
            if (target is null || !Access.IsMember(target.Group, me.Id))
                return FieldProblem("assignmentId", "You can only move a task to an assignment in a group you belong to.");
            targetGroup = target.Group;
        }

        if (dto.AssigneeId is not null && !Access.IsMember(targetGroup, dto.AssigneeId.Value))
            return FieldProblem("assigneeId", "The assignee must be a member of the assignment's group.");

        mapper.Map(dto, task);
        task.Title = task.Title.Trim();
        task.UpdatedAt = DateTime.UtcNow;
        await tasks.SaveChangesAsync(ct);

        return Ok(mapper.Map<TaskReadDto>(await tasks.GetDetailsAsync(id, ct)));
    }

    [HttpPatch("{id:int}")]
    [Consumes("application/json-patch+json", "application/json")]
    [ProducesResponseType<TaskReadDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskReadDto>> Patch(int id, [FromBody] List<PatchOperationDto> patch, CancellationToken ct)
    {
        var task = await tasks.FindAsync(id, ct);
        if (task is null || !Access.CanView(task.Assignment.Group, me)) return NotFoundProblem("Task", id);
        if (!Access.IsMember(task.Assignment.Group, me.Id)) return ForbiddenProblem("Only members of the group can edit this task.");

        var dto = mapper.Map<TaskPatchDto>(task);
        if (!TryApplyPatch(dto, patch)) return ValidationProblem(ModelState);

        if (dto.AssigneeId is not null && !Access.IsMember(task.Assignment.Group, dto.AssigneeId.Value))
            return FieldProblem("assigneeId", "The assignee must be a member of the assignment's group.");

        mapper.Map(dto, task);
        task.Title = task.Title.Trim();
        task.UpdatedAt = DateTime.UtcNow;
        await tasks.SaveChangesAsync(ct);

        return Ok(mapper.Map<TaskReadDto>(await tasks.GetDetailsAsync(id, ct)));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var task = await tasks.FindAsync(id, ct);
        if (task is null || !Access.CanView(task.Assignment.Group, me)) return NotFoundProblem("Task", id);
        if (!Access.IsMember(task.Assignment.Group, me.Id)) return ForbiddenProblem("Only members of the group can delete this task.");

        tasks.Remove(task);
        await tasks.SaveChangesAsync(ct);
        return NoContent();
    }
}
