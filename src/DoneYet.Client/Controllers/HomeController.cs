using DoneYet.Client.Models;
using DoneYet.Client.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoneYet.Client.Controllers;

public class TodayViewModel
{
    public List<AssignmentDto> Late { get; set; } = new();
    public List<AssignmentDto> Upcoming { get; set; } = new();
    public List<TaskDto> MyOpenTasks { get; set; } = new();
    public List<TaskDto> MyDoneTasks { get; set; } = new();
    public int DueSoon { get; set; }
}

public class HomeController(DoneYetApi api, Clock clock) : AppController
{
    public async Task<IActionResult> Index()
    {
        // Two GET-all calls run in parallel: every assignment I can see, and the tasks assigned to me.
        var assignmentsTask = api.GetAssignmentsAsync();
        var tasksTask = api.GetTasksAsync(mine: true);
        await Task.WhenAll(assignmentsTask, tasksTask);

        var open = assignmentsTask.Result.Where(a => a.Status != WorkStatus.Completed).ToList();
        var model = new TodayViewModel
        {
            Late = open.Where(a => clock.DaysUntil(a.DueAt) < 0).OrderBy(a => a.DueAt).ToList(),
            Upcoming = open.Where(a => clock.DaysUntil(a.DueAt) >= 0).OrderBy(a => a.DueAt).ToList(),
            MyOpenTasks = tasksTask.Result.Where(t => t.Status != WorkStatus.Completed).ToList(),
            MyDoneTasks = tasksTask.Result.Where(t => t.Status == WorkStatus.Completed).OrderByDescending(t => t.UpdatedAt).Take(4).ToList()
        };
        model.DueSoon = model.Upcoming.Count(a => clock.DaysUntil(a.DueAt) <= 3);
        return View(model);
    }

    [AllowAnonymous, Route("error")]
    public IActionResult Error() => View("Problem", new ApiException(System.Net.HttpStatusCode.InternalServerError,
        "Something broke on our side", "The page hit an unexpected error. Go back and try again; if it keeps happening, check the client logs."));
}
