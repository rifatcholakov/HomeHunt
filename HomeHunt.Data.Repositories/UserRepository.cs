using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HomeHunt.Data.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly ApplicationDbContext _context;

        public UserRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public Task<int> CountAsync(CancellationToken cancellationToken = default)
        {
            return _context.Users.CountAsync(cancellationToken);
        }

        public async Task<PagedResponseData<UserSummary>> GetPagedAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            IQueryable<UserSummary> query = Summaries();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                query = query.Where(u => u.Email.Contains(term));
            }

            return await query
                .OrderBy(u => u.Email)
                .ToPagedAsync(page, pageSize, cancellationToken);
        }

        public async Task<UserSummary?> GetAsync(string id, CancellationToken cancellationToken = default)
        {
            return await Summaries().FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        }

        public async Task<Dictionary<string, List<string>>> GetRoleNamesAsync(IReadOnlyCollection<string> userIds, CancellationToken cancellationToken = default)
        {
            var userRoles = await (
                from userRole in _context.UserRoles
                join role in _context.Roles on userRole.RoleId equals role.Id
                where userIds.Contains(userRole.UserId)
                select new { userRole.UserId, RoleName = role.Name! })
                .ToListAsync(cancellationToken);

            return userRoles
                .GroupBy(r => r.UserId)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(r => r.RoleName).OrderBy(name => name).ToList());
        }

        private IQueryable<UserSummary> Summaries()
        {
            return _context.Users.AsNoTracking()
                .Select(u => new UserSummary
                {
                    Id = u.Id,
                    Email = u.Email!,
                    AgentId = _context.Agents
                        .Where(a => a.UserId == u.Id)
                        .Select(a => (int?)a.Id)
                        .FirstOrDefault(),
                    PropertyCount = _context.Properties.Count(p => p.Agent.UserId == u.Id)
                });
        }
    }
}
