using HomeHunt.Data.Repositories.Contracts;
using AutoMapper.QueryableExtensions;
using HomeHunt.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeHunt.Data.Repositories
{
    public class FavoriteRepository : Repository<FavoriteProperty>, IFavoriteRepository
    {
        private readonly AutoMapper.IConfigurationProvider _mapping;

        public FavoriteRepository(ApplicationDbContext context, AutoMapper.IConfigurationProvider mapping)
            : base(context)
        {
            _mapping = mapping;
        }

        public async Task<bool> ExistsAsync(string userId, int propertyId, CancellationToken cancellationToken = default)
        {
            return await Set.AnyAsync(f => f.UserId == userId && f.PropertyId == propertyId, cancellationToken);
        }

        public async Task<FavoriteProperty?> FindAsync(string userId, int propertyId, CancellationToken cancellationToken = default)
        {
            return await Set.FindAsync(new object[] { userId, propertyId }, cancellationToken);
        }

        public async Task<List<int>> GetPropertyIdsAsync(string userId, CancellationToken cancellationToken = default)
        {
            return await Set.AsNoTracking()
                .Where(f => f.UserId == userId)
                .Select(f => f.PropertyId)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<TDto>> GetPropertiesAsync<TDto>(string userId, CancellationToken cancellationToken = default)
        {
            return await Set.AsNoTracking()
                .Where(f => f.UserId == userId)
                .OrderByDescending(f => f.CreatedOn)
                .Select(f => f.Property)
                .ProjectTo<TDto>(_mapping)
                .ToListAsync(cancellationToken);
        }
    }
}
