using DoneYet.Api.Data;
using DoneYet.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DoneYet.Api.Repositories;

public interface ICourseRepository : IRepository<Course>
{
    Task<List<Course>> GetAllAsync(string? term, CancellationToken ct = default);

    Task<Course?> GetDetailsAsync(int id, CancellationToken ct = default);

    Task<Course?> FindAsync(int id, CancellationToken ct = default);

    Task<bool> ExistsAsync(int id, CancellationToken ct = default);
    Task<bool> CodeTakenAsync(string code, string term, int? exceptId, CancellationToken ct = default);
    Task<bool> HasGroupsAsync(int id, CancellationToken ct = default);
}

public class CourseRepository(AppDbContext db) : Repository<Course>(db), ICourseRepository
{
    private IQueryable<Course> WithDetails() => Set.AsNoTracking().Include(c => c.Instructor).Include(c => c.Groups);

    public Task<List<Course>> GetAllAsync(string? term, CancellationToken ct = default)
    {
        var query = WithDetails();
        if (!string.IsNullOrWhiteSpace(term)) query = query.Where(c => c.Term == term);
        return query.OrderBy(c => c.Code).ThenBy(c => c.Term).ToListAsync(ct);
    }

    public Task<Course?> GetDetailsAsync(int id, CancellationToken ct = default) =>
        WithDetails().FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<Course?> FindAsync(int id, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> ExistsAsync(int id, CancellationToken ct = default) => Set.AnyAsync(c => c.Id == id, ct);

    public Task<bool> CodeTakenAsync(string code, string term, int? exceptId, CancellationToken ct = default) =>
        Set.AnyAsync(c => c.Code == code && c.Term == term && (exceptId == null || c.Id != exceptId), ct);

    public Task<bool> HasGroupsAsync(int id, CancellationToken ct = default) =>
        Db.Groups.AnyAsync(g => g.CourseId == id, ct);
}
