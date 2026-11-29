using HomeHunt.Data.Repositories.Contracts;
using AutoMapper.QueryableExtensions;
using HomeHunt.Common;
using HomeHunt.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeHunt.Data.Repositories
{
    public class LocationRepository : Repository<Location>, ILocationRepository
    {
        private readonly AutoMapper.IConfigurationProvider _mapping;

        public LocationRepository(ApplicationDbContext context, AutoMapper.IConfigurationProvider mapping)
            : base(context)
        {
            _mapping = mapping;
        }

        public async Task<PagedResponseData<TDto>> GetPagedAsync<TDto>(int page, int pageSize, CancellationToken cancellationToken = default)
        {
            return await Set.AsNoTracking()
                .OrderBy(l => l.City)
                .ThenBy(l => l.Neighborhood)
                .ProjectTo<TDto>(_mapping)
                .ToPagedAsync(page, pageSize, cancellationToken);
        }

        public async Task<TDto?> GetAsync<TDto>(int id, CancellationToken cancellationToken = default)
        {
            return await Set.AsNoTracking()
                .Where(l => l.Id == id)
                .ProjectTo<TDto>(_mapping)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<List<TDto>> GetAllAsync<TDto>(CancellationToken cancellationToken = default)
        {
            return await Set.AsNoTracking()
                .OrderBy(l => l.City)
                .ThenBy(l => l.Neighborhood)
                .ProjectTo<TDto>(_mapping)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<string>> GetCitiesAsync(CancellationToken cancellationToken = default)
        {
            return await Set.AsNoTracking()
                .Select(l => l.City)
                .Distinct()
                .OrderBy(city => city)
                .ToListAsync(cancellationToken);
        }

        public async Task<Location?> FindAsync(int id, CancellationToken cancellationToken = default)
        {
            return await Set.FindAsync(new object[] { id }, cancellationToken);
        }

        public async Task<Location?> FindWithPropertiesAsync(int id, CancellationToken cancellationToken = default)
        {
            return await Set
                .Include(l => l.Properties)
                    .ThenInclude(p => p.Images)
                .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        }

        public async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
        {
            return await Set.AnyAsync(l => l.Id == id, cancellationToken);
        }

        public async Task<bool> ExistsAsync(string city, string neighborhood, int excludeId, CancellationToken cancellationToken = default)
        {
            return await Set.AnyAsync(l => l.City == city && l.Neighborhood == neighborhood && l.Id != excludeId, cancellationToken);
        }

        public async Task<string?> GetCityByPostalCodeAsync(string postalCode, int excludeId, CancellationToken cancellationToken = default)
        {
            return await Set.AsNoTracking()
                .Where(l => l.PostalCode == postalCode && l.Id != excludeId)
                .Select(l => l.City)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
