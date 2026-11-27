using DoneYet.Api.Data;
using DoneYet.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DoneYet.Api.Repositories;

public interface IGroupRepository : IRepository<Group>
{
    Task<List<Group>> GetVisibleAsync(int userId, bool isInstructor, int? courseId, CancellationToken ct = default);

    Task<Group?> GetDetailsAsync(int id, CancellationToken ct = default);

    Task<Group?> FindAsync(int id, CancellationToken ct = default);

    void AddMember(GroupMember member);
    void RemoveMember(GroupMember member);

    Task UnassignTasksAsync(int groupId, int userId, CancellationToken ct = default);
}

public class GroupRepository(AppDbContext db) : Repository<Group>(db), IGroupRepository
{
    private IQueryable<Group> WithDetails() => Set.AsNoTracking()
        .Include(g => g.Course)
        .Include(g => g.Owner)
        .Include(g => g.Members).ThenInclude(m => m.User)
        .Include(g => g.Assignments)
        .AsSplitQuery();

    public Task<List<Group>> GetVisibleAsync(int userId, bool isInstructor, int? courseId, CancellationToken ct = default)
    {
        var query = WithDetails().Where(g =>
            g.Members.Any(m => m.UserId == userId) || (isInstructor && g.Course.InstructorId == userId));

        if (courseId is not null) query = query.Where(g => g.CourseId == courseId);

        return query.OrderBy(g => g.Course.Code).ThenBy(g => g.Name).ToListAsync(ct);
    }

    public Task<Group?> GetDetailsAsync(int id, CancellationToken ct = default) =>
        WithDetails().FirstOrDefaultAsync(g => g.Id == id, ct);

    public Task<Group?> FindAsync(int id, CancellationToken ct = default) =>
        Set.Include(g => g.Course).Include(g => g.Members).FirstOrDefaultAsync(g => g.Id == id, ct);

    public void AddMember(GroupMember member) => Db.GroupMembers.Add(member);

    public void RemoveMember(GroupMember member) => Db.GroupMembers.Remove(member);

    public async Task UnassignTasksAsync(int groupId, int userId, CancellationToken ct = default)
    {
        var tasks = await Db.Tasks
            .Where(t => t.Assignment.GroupId == groupId && t.AssigneeId == userId)
            .ToListAsync(ct);

        foreach (var task in tasks)
        {
            task.AssigneeId = null;
            task.UpdatedAt = DateTime.UtcNow;
        }
    }
}
