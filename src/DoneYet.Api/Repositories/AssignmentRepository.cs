using DoneYet.Api.Data;
using DoneYet.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DoneYet.Api.Repositories;

public interface IAssignmentRepository : IRepository<Assignment>
{
    Task<List<Assignment>> GetVisibleAsync(int userId, bool isInstructor, int? groupId, WorkStatus? status, CancellationToken ct = default);
    Task<Assignment?> GetDetailsAsync(int id, CancellationToken ct = default);

    Task<Assignment?> FindAsync(int id, CancellationToken ct = default);
}

public class AssignmentRepository(AppDbContext db) : Repository<Assignment>(db), IAssignmentRepository
{
    private IQueryable<Assignment> WithDetails() => Set.AsNoTracking()
        .Include(a => a.Group).ThenInclude(g => g.Course)
        .Include(a => a.Tasks)
        .AsSplitQuery();

    public Task<List<Assignment>> GetVisibleAsync(int userId, bool isInstructor, int? groupId, WorkStatus? status, CancellationToken ct = default)
    {
        var query = WithDetails().Where(a =>
            a.Group.Members.Any(m => m.UserId == userId) || (isInstructor && a.Group.Course.InstructorId == userId));

        if (groupId is not null) query = query.Where(a => a.GroupId == groupId);
        if (status is not null) query = query.Where(a => a.Status == status);

        return query.OrderBy(a => a.DueAt).ToListAsync(ct);
    }

    public Task<Assignment?> GetDetailsAsync(int id, CancellationToken ct = default) =>
        WithDetails().FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<Assignment?> FindAsync(int id, CancellationToken ct = default) =>
        Set.Include(a => a.Group).ThenInclude(g => g.Course)
           .Include(a => a.Group).ThenInclude(g => g.Members)
           .Include(a => a.Tasks)
           .AsSplitQuery()
           .FirstOrDefaultAsync(a => a.Id == id, ct);
}
