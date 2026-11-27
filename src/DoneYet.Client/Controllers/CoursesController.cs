using System.Net;
using DoneYet.Client.Models;
using DoneYet.Client.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoneYet.Client.Controllers;

public class CourseDetailsViewModel
{
    public CourseDto Course { get; set; } = null!;
    public List<GroupDto> MyGroups { get; set; } = new();
    public List<UserDto> Instructors { get; set; } = new();
    public bool CanEdit { get; set; }
}

[Route("courses")]
public class CoursesController(DoneYetApi api) : AppController
{
    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await api.GetCoursesAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var course = await api.GetCourseAsync(id);
        var canEdit = course.CreatedById == MyId;
        var groups = await api.GetGroupsAsync(courseId: id);
        return View(new CourseDetailsViewModel
        {
            Course = course,
            MyGroups = groups,
            CanEdit = canEdit,
            Instructors = canEdit ? await api.GetUsersAsync(UserRole.Instructor) : new()
        });
    }

    [HttpGet("new")]
    public async Task<IActionResult> New() =>
        View("Form", new CourseForm { Instructors = await api.GetUsersAsync(UserRole.Instructor) });

    [HttpPost("new"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CourseForm form)
    {
        if (!ModelState.IsValid) return await Redisplay(form);
        try
        {
            var created = await api.CreateCourseAsync(new CourseWrite(form.Code, form.Title, form.Term, form.InstructorId));
            Flash($"Added {created.Code}.");
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (ApiException ex) when (ex.Status is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
        {
            AddApiErrors(ex, form);
            return await Redisplay(form);
        }
    }

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await api.GetCourseAsync(id);
        return View("Form", new CourseForm
        {
            Id = c.Id, Code = c.Code, Title = c.Title, Term = c.Term, InstructorId = c.InstructorId,
            Instructors = await api.GetUsersAsync(UserRole.Instructor)
        });
    }

    [HttpPost("{id:int}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, CourseForm form)
    {
        form.Id = id;
        if (!ModelState.IsValid) return await Redisplay(form);
        try
        {
            await api.ReplaceCourseAsync(id, new CourseWrite(form.Code, form.Title, form.Term, form.InstructorId));
            Flash("Course saved.");
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ApiException ex) when (ex.Status is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
        {
            AddApiErrors(ex, form);
            return await Redisplay(form);
        }
    }

    [HttpPost("{id:int}/instructor"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Instructor(int id, int? instructorId)
    {
        var course = await api.PatchCourseAsync(id, PatchOp.Replace("instructorId", instructorId));
        Flash(course.InstructorName is null ? "Instructor removed." : $"{course.InstructorName} now teaches {course.Code}.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await api.DeleteCourseAsync(id);
        Flash("Course deleted.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> Redisplay(CourseForm form)
    {
        form.Instructors = await api.GetUsersAsync(UserRole.Instructor);
        return View("Form", form);
    }
}
