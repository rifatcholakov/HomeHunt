using HomeHunt.Data.Repositories.Contracts;
using AutoMapper.QueryableExtensions;
using HomeHunt.Common;
using HomeHunt.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeHunt.Data.Repositories
{
    public class AgentRepository : Repository<Agent>, IAgentRepository
    {
        private readonly AutoMapper.IConfigurationProvider _mapping;

        public AgentRepository(ApplicationDbContext context, AutoMapper.IConfigurationProvider mapping)
            : base(context)
        {
            _mapping = mapping;
        }

        public async Task<PagedResponseData<TDto>> GetPagedAsync<TDto>(int page, int pageSize, CancellationToken cancellationToken = default)
        {
            return await Set.AsNoTracking()
                .OrderBy(a => a.FirstName)
                .ThenBy(a => a.LastName)
                .ProjectTo<TDto>(_mapping)
                .ToPagedAsync(page, pageSize, cancellationToken);
        }

        public async Task<TDto?> GetAsync<TDto>(int id, CancellationToken cancellationToken = default)
        {
            return await Set.AsNoTracking()
                .Where(a => a.Id == id)
                .ProjectTo<TDto>(_mapping)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<List<TDto>> GetAllAsync<TDto>(CancellationToken cancellationToken = default)
        {
            return await Set.AsNoTracking()
                .OrderBy(a => a.FirstName)
                .ThenBy(a => a.LastName)
                .ProjectTo<TDto>(_mapping)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<TDto>> GetTopAsync<TDto>(int count, CancellationToken cancellationToken = default)
        {
            return await Set.AsNoTracking()
                .OrderByDescending(a => a.Properties.Count)
                .ThenBy(a => a.FirstName)
                .Take(count)
                .ProjectTo<TDto>(_mapping)
                .ToListAsync(cancellationToken);
        }

        public async Task<Agent?> FindAsync(int id, CancellationToken cancellationToken = default)
        {
            return await Set.FindAsync(new object[] { id }, cancellationToken);
        }

        public async Task<Agent?> FindByUserIdAsync(string userId, CancellationToken cancellationToken = default)
        {
            return await Set.FirstOrDefaultAsync(a => a.UserId == userId, cancellationToken);
        }

        public async Task<Agent?> FindWithPropertiesAsync(int id, CancellationToken cancellationToken = default)
        {
            return await Set
                .Include(a => a.Properties)
                    .ThenInclude(p => p.Images)
                .Include(a => a.User)
                .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        }

        public async Task<int?> GetIdByUserIdAsync(string userId, CancellationToken cancellationToken = default)
        {
            return await Set.AsNoTracking()
                .Where(a => a.UserId == userId)
                .Select(a => (int?)a.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
        {
            return await Set.AnyAsync(a => a.Id == id, cancellationToken);
        }

        public async Task<bool> ExistsForUserAsync(string userId, CancellationToken cancellationToken = default)
        {
            return await Set.AnyAsync(a => a.UserId == userId, cancellationToken);
        }

        public async Task<bool> PhoneExistsAsync(string phone, int excludeId, CancellationToken cancellationToken = default)
        {
            return await Set.AnyAsync(a => a.Phone == phone && a.Id != excludeId, cancellationToken);
        }
    }
}
