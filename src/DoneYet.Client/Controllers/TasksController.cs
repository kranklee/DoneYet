using System.Net;
using DoneYet.Client.Models;
using DoneYet.Client.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoneYet.Client.Controllers;

[Route("tasks")]
public class TasksController(DoneYetApi api, Clock clock) : AppController
{
    [HttpPost("new"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TaskForm form)
    {
        if (!ModelState.IsValid) return await Redisplay(form);
        try
        {
            var created = await api.CreateTaskAsync(new TaskCreate(
                form.Title, form.Notes, form.DueLocal is null ? null : clock.ToUtc(form.DueLocal.Value),
                form.AssignmentId, form.AssigneeId, form.Status));
            Stamped($"task-{created.Id}");
            return Redirect($"/assignments/{form.AssignmentId}#tasks");
        }
        catch (ApiException ex) when (ex.Status == HttpStatusCode.BadRequest)
        {
            AddApiErrors(ex, form, new Dictionary<string, string> { ["dueat"] = nameof(TaskForm.DueLocal) });
            return await Redisplay(form);
        }
    }

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var t = await api.GetTaskAsync(id);
        return await Redisplay(new TaskForm
        {
            Id = t.Id, Title = t.Title, Notes = t.Notes, Status = t.Status, AssignmentId = t.AssignmentId,
            AssigneeId = t.AssigneeId, DueLocal = t.DueAt is null ? null : clock.Local(t.DueAt.Value)
        });
    }

    [HttpPost("{id:int}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, TaskForm form)
    {
        form.Id = id;
        if (!ModelState.IsValid) return await Redisplay(form);
        try
        {
            await api.ReplaceTaskAsync(id, new TaskUpdate(
                form.Title, form.Notes, form.Status, form.DueLocal is null ? null : clock.ToUtc(form.DueLocal.Value),
                form.AssignmentId, form.AssigneeId));
            Flash("Task saved.");
            Stamped($"task-{id}");
            return Redirect($"/assignments/{form.AssignmentId}#tasks");
        }
        catch (ApiException ex) when (ex.Status == HttpStatusCode.BadRequest)
        {
            AddApiErrors(ex, form, new Dictionary<string, string> { ["dueat"] = nameof(TaskForm.DueLocal) });
            return await Redisplay(form);
        }
    }

    [HttpPost("{id:int}/status"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Status(int id, WorkStatus status, string? returnUrl)
    {
        await api.PatchTaskAsync(id, PatchOp.Replace("status", status));
        Stamped($"task-{id}");
        return BackTo(returnUrl, "/");
    }

    [HttpPost("{id:int}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int assignmentId)
    {
        await api.DeleteTaskAsync(id);
        Flash("Task deleted.");
        return Redirect($"/assignments/{assignmentId}#tasks");
    }

    private async Task<IActionResult> Redisplay(TaskForm form)
    {
        var assignment = await api.GetAssignmentAsync(form.AssignmentId);
        var group = await api.GetGroupAsync(assignment.GroupId);
        form.Assignment = assignment;
        form.Members = group.Members;
        return View("Form", form);
    }
}
