using DoneYet.Api.Dtos.Common;
using DoneYet.Api.Models;
using DoneYet.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoneYet.Api.Controllers;

[ApiController]
[Authorize]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected ObjectResult NotFoundProblem(string resource, int id) =>
        Problem(statusCode: StatusCodes.Status404NotFound,
                title: $"{resource} not found",
                detail: $"There is no {resource.ToLowerInvariant()} with id {id}, or you do not have access to it.");

    protected ObjectResult ForbiddenProblem(string detail) =>
        Problem(statusCode: StatusCodes.Status403Forbidden, title: "Not allowed", detail: detail);

    protected ObjectResult ConflictProblem(string detail) =>
        Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict", detail: detail);

    protected ActionResult FieldProblem(string field, string message)
    {
        ModelState.AddModelError(field, message);
        return ValidationProblem(ModelState);
    }

    protected bool TryApplyPatch<T>(T dto, IReadOnlyList<PatchOperationDto> patch) where T : class
    {
        var errors = JsonPatchApplier.Apply(dto, patch);
        foreach (var error in errors) ModelState.AddModelError("patch", error);
        return errors.Count == 0 && TryValidateModel(dto);
    }
}

public static class Access
{
    public static bool IsMember(Group group, int userId) => group.Members.Any(m => m.UserId == userId);

    public static bool CanView(Group group, ICurrentUser me) =>
        IsMember(group, me.Id) || (me.IsInstructor && group.Course.InstructorId == me.Id);

    public static bool IsOwner(Group group, ICurrentUser me) => group.OwnerId == me.Id;
}
