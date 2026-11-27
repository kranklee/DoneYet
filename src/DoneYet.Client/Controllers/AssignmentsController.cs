using System.Net;
using DoneYet.Client.Models;
using DoneYet.Client.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoneYet.Client.Controllers;

public class AssignmentListViewModel
{
    public List<AssignmentDto> Items { get; set; } = new();
    public List<GroupDto> Groups { get; set; } = new();
    public int? GroupId { get; set; }
    public WorkStatus? Status { get; set; }
}

public class AssignmentDetailsViewModel
{
    public AssignmentDto Assignment { get; set; } = null!;
    public List<TaskDto> Tasks { get; set; } = new();
    public GroupDto Group { get; set; } = null!;
    public bool IsMember { get; set; }
    public TaskForm NewTask { get; set; } = new();
}

[Route("assignments")]
public class AssignmentsController(DoneYetApi api, Clock clock) : AppController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int? groupId, WorkStatus? status)
    {
        var itemsTask = api.GetAssignmentsAsync(groupId, status);
        var groupsTask = api.GetGroupsAsync();
        await Task.WhenAll(itemsTask, groupsTask);
        return View(new AssignmentListViewModel { Items = itemsTask.Result, Groups = groupsTask.Result, GroupId = groupId, Status = status });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var assignment = await api.GetAssignmentAsync(id);
        var tasksTask = api.GetTasksAsync(assignmentId: id);
        var groupTask = api.GetGroupAsync(assignment.GroupId);
        await Task.WhenAll(tasksTask, groupTask);

        return View(new AssignmentDetailsViewModel
        {
            Assignment = assignment,
            Tasks = tasksTask.Result,
            Group = groupTask.Result,
            IsMember = groupTask.Result.Members.Any(m => m.UserId == MyId),
            NewTask = new TaskForm { AssignmentId = id, AssigneeId = MyId }
        });
    }

    [HttpGet("new")]
    public async Task<IActionResult> New(int? groupId) =>
        await Redisplay(new AssignmentForm { GroupId = groupId, DueLocal = clock.Today.AddDays(7).AddHours(23).AddMinutes(59) });

    [HttpPost("new"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AssignmentForm form)
    {
        if (!ModelState.IsValid) return await Redisplay(form);
        try
        {
            var created = await api.CreateAssignmentAsync(new AssignmentCreate(
                form.Title, form.Description, clock.ToUtc(form.DueLocal!.Value), form.GroupId!.Value, form.Status));
            Flash("Assignment added. Break it into tasks below.");
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (ApiException ex) when (ex.Status == HttpStatusCode.BadRequest)
        {
            AddApiErrors(ex, form, new Dictionary<string, string> { ["dueat"] = nameof(AssignmentForm.DueLocal) });
            return await Redisplay(form);
        }
    }

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var a = await api.GetAssignmentAsync(id);
        return await Redisplay(new AssignmentForm
        {
            Id = a.Id, Title = a.Title, Description = a.Description, DueLocal = clock.Local(a.DueAt),
            GroupId = a.GroupId, Status = a.Status
        });
    }

    [HttpPost("{id:int}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, AssignmentForm form)
    {
        form.Id = id;
        if (!ModelState.IsValid) return await Redisplay(form);
        try
        {
            await api.ReplaceAssignmentAsync(id, new AssignmentUpdate(
                form.Title, form.Description, clock.ToUtc(form.DueLocal!.Value), form.Status, form.GroupId!.Value));
            Flash("Assignment saved.");
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ApiException ex) when (ex.Status == HttpStatusCode.BadRequest)
        {
            AddApiErrors(ex, form, new Dictionary<string, string> { ["dueat"] = nameof(AssignmentForm.DueLocal) });
            return await Redisplay(form);
        }
    }

    [HttpPost("{id:int}/status"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Status(int id, WorkStatus status, string? returnUrl)
    {
        await api.PatchAssignmentAsync(id, PatchOp.Replace("status", status));
        Stamped($"assignment-{id}");
        return BackTo(returnUrl, $"/assignments/{id}");
    }

    [HttpPost("{id:int}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int groupId)
    {
        await api.DeleteAssignmentAsync(id);
        Flash("Assignment deleted.");
        return RedirectToAction("Details", "Groups", new { id = groupId });
    }

    private async Task<IActionResult> Redisplay(AssignmentForm form)
    {
        // Only groups I belong to: instructors can read supervised groups but not add work to them.
        var groups = await api.GetGroupsAsync();
        form.Groups = groups.Where(g => g.Members.Any(m => m.UserId == MyId)).ToList();
        return View("Form", form);
    }
}
