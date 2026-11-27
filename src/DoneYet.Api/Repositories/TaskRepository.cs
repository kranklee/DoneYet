using DoneYet.Api.Data;
using DoneYet.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DoneYet.Api.Repositories;

public interface ITaskRepository : IRepository<TaskItem>
{
    Task<List<TaskItem>> GetVisibleAsync(int userId, bool isInstructor, int? assignmentId, int? assigneeId, WorkStatus? status, CancellationToken ct = default);
    Task<TaskItem?> GetDetailsAsync(int id, CancellationToken ct = default);

    Task<TaskItem?> FindAsync(int id, CancellationToken ct = default);
}

public class TaskRepository(AppDbContext db) : Repository<TaskItem>(db), ITaskRepository
{
    private IQueryable<TaskItem> WithDetails() => Set.AsNoTracking()
        .Include(t => t.Assignment)
        .Include(t => t.Assignee);

    public Task<List<TaskItem>> GetVisibleAsync(int userId, bool isInstructor, int? assignmentId, int? assigneeId, WorkStatus? status, CancellationToken ct = default)
    {
        var query = WithDetails().Where(t =>
            t.Assignment.Group.Members.Any(m => m.UserId == userId) ||
            (isInstructor && t.Assignment.Group.Course.InstructorId == userId));

        if (assignmentId is not null) query = query.Where(t => t.AssignmentId == assignmentId);
        if (assigneeId is not null) query = query.Where(t => t.AssigneeId == assigneeId);
        if (status is not null) query = query.Where(t => t.Status == status);

        return query
            .OrderBy(t => t.Status == WorkStatus.Completed)
            .ThenBy(t => t.DueAt ?? t.Assignment.DueAt)
            .ThenBy(t => t.Id)
            .ToListAsync(ct);
    }

    public Task<TaskItem?> GetDetailsAsync(int id, CancellationToken ct = default) =>
        WithDetails().FirstOrDefaultAsync(t => t.Id == id, ct);

    public Task<TaskItem?> FindAsync(int id, CancellationToken ct = default) =>
        Set.Include(t => t.Assignment).ThenInclude(a => a.Group).ThenInclude(g => g.Course)
           .Include(t => t.Assignment).ThenInclude(a => a.Group).ThenInclude(g => g.Members)
           .AsSplitQuery()
           .FirstOrDefaultAsync(t => t.Id == id, ct);
}
