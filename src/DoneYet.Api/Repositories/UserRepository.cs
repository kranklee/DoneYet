using DoneYet.Api.Data;
using DoneYet.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DoneYet.Api.Repositories;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
    Task<List<User>> SearchAsync(string? search, UserRole? role, CancellationToken ct = default);
    Task<List<int>> ExistingIdsAsync(IEnumerable<int> ids, CancellationToken ct = default);
}

public class UserRepository(AppDbContext db) : Repository<User>(db), IUserRepository
{
    public Task<User?> GetByIdAsync(int id, CancellationToken ct = default) =>
        Set.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) =>
        Set.AnyAsync(u => u.Email == email, ct);

    public Task<List<User>> SearchAsync(string? search, UserRole? role, CancellationToken ct = default)
    {
        var query = Set.AsNoTracking();
        if (role is not null) query = query.Where(u => u.Role == role);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(u => EF.Functions.ILike(u.FullName, term) || EF.Functions.ILike(u.Email, term));
        }
        return query.OrderBy(u => u.FullName).ToListAsync(ct);
    }

    public Task<List<int>> ExistingIdsAsync(IEnumerable<int> ids, CancellationToken ct = default)
    {
        var list = ids.Distinct().ToList();
        return Set.Where(u => list.Contains(u.Id)).Select(u => u.Id).ToListAsync(ct);
    }
}
