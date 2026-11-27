using System.Net;
using DoneYet.Client.Models;
using DoneYet.Client.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoneYet.Client.Controllers;

public class GroupDetailsViewModel
{
    public GroupDto Group { get; set; } = null!;
    public List<AssignmentDto> Assignments { get; set; } = new();
    public List<UserDto> Addable { get; set; } = new();
    public bool IsOwner { get; set; }
    public bool IsMember { get; set; }
}

[Route("groups")]
public class GroupsController(DoneYetApi api) : AppController
{
    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await api.GetGroupsAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var groupTask = api.GetGroupAsync(id);
        var assignmentsTask = api.GetAssignmentsAsync(groupId: id);
        await Task.WhenAll(groupTask, assignmentsTask);

        var group = groupTask.Result;
        var isOwner = group.OwnerId == MyId;
        var addable = new List<UserDto>();
        if (isOwner)
        {
            var memberIds = group.Members.Select(m => m.UserId).ToHashSet();
            addable = (await api.GetUsersAsync(UserRole.Student)).Where(u => !memberIds.Contains(u.Id)).ToList();
        }

        return View(new GroupDetailsViewModel
        {
            Group = group,
            Assignments = assignmentsTask.Result,
            Addable = addable,
            IsOwner = isOwner,
            IsMember = group.Members.Any(m => m.UserId == MyId)
        });
    }

    [HttpGet("new")]
    public async Task<IActionResult> New(int? courseId) => await Redisplay(new GroupForm { CourseId = courseId });

    [HttpPost("new"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(GroupForm form)
    {
        if (!ModelState.IsValid) return await Redisplay(form);
        try
        {
            var created = await api.CreateGroupAsync(new GroupCreate(form.Name, form.Description, form.CourseId!.Value, form.MemberIds));
            Flash($"{created.Name} is set up. Add the first assignment next.");
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (ApiException ex) when (ex.Status == HttpStatusCode.BadRequest)
        {
            AddApiErrors(ex, form);
            return await Redisplay(form);
        }
    }

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var g = await api.GetGroupAsync(id);
        return await Redisplay(new GroupForm { Id = g.Id, Name = g.Name, Description = g.Description, CourseId = g.CourseId });
    }

    [HttpPost("{id:int}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, GroupForm form)
    {
        form.Id = id;
        if (!ModelState.IsValid) return await Redisplay(form);
        try
        {
            await api.ReplaceGroupAsync(id, new GroupUpdate(form.Name, form.Description, form.CourseId!.Value));
            Flash("Group saved.");
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ApiException ex) when (ex.Status == HttpStatusCode.BadRequest)
        {
            AddApiErrors(ex, form);
            return await Redisplay(form);
        }
    }

    [HttpPost("{id:int}/note"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Note(int id, string? description)
    {
        await api.PatchGroupAsync(id, PatchOp.Replace("description", string.IsNullOrWhiteSpace(description) ? null : description.Trim()));
        Flash("Note updated.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await api.DeleteGroupAsync(id);
        Flash("Group deleted, along with its assignments and tasks.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:int}/members"), ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMember(int id, int userId)
    {
        var group = await api.AddMemberAsync(id, userId);
        var added = group.Members.FirstOrDefault(m => m.UserId == userId);
        Flash($"{added?.FullName ?? "Member"} joined {group.Name}.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/members/{userId:int}/remove"), ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveMember(int id, int userId)
    {
        await api.RemoveMemberAsync(id, userId);
        if (userId == MyId)
        {
            Flash("You left the group.");
            return RedirectToAction(nameof(Index));
        }
        Flash("Member removed. Their tasks in this group are now unassigned.");
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> Redisplay(GroupForm form)
    {
        var coursesTask = api.GetCoursesAsync();
        var peopleTask = form.Id is null ? api.GetUsersAsync(UserRole.Student) : Task.FromResult(new List<UserDto>());
        await Task.WhenAll(coursesTask, peopleTask);
        form.Courses = coursesTask.Result;
        form.People = peopleTask.Result.Where(u => u.Id != MyId).ToList();
        return View("Form", form);
    }
}
