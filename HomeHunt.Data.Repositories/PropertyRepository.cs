using HomeHunt.Data.Repositories.Contracts;
using AutoMapper.QueryableExtensions;
using HomeHunt.Common;
using HomeHunt.Common.Enums;
using HomeHunt.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeHunt.Data.Repositories
{
    public class PropertyRepository : Repository<Property>, IPropertyRepository
    {
        private readonly AutoMapper.IConfigurationProvider _mapping;

        public PropertyRepository(ApplicationDbContext context, AutoMapper.IConfigurationProvider mapping)
            : base(context)
        {
            _mapping = mapping;
        }

        public async Task<PagedResponseData<TDto>> SearchAsync<TDto>(PropertySearchCriteria criteria, CancellationToken cancellationToken = default)
        {
            IQueryable<Property> query = Set.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(criteria.City))
            {
                query = query.Where(p => p.Location.City == criteria.City);
            }

            if (criteria.PropertyType.HasValue)
            {
                query = query.Where(p => p.PropertyType == criteria.PropertyType.Value);
            }

            if (criteria.ListingType.HasValue)
            {
                query = query.Where(p => p.ListingType == criteria.ListingType.Value);
            }

            if (criteria.MinPrice.HasValue)
            {
                query = query.Where(p => p.Price >= criteria.MinPrice.Value);
            }

            if (criteria.MaxPrice.HasValue)
            {
                query = query.Where(p => p.Price <= criteria.MaxPrice.Value);
            }

            if (criteria.MinBedrooms.HasValue)
            {
                query = query.Where(p => p.Bedrooms >= criteria.MinBedrooms.Value);
            }

            if (criteria.MinArea.HasValue)
            {
                query = query.Where(p => p.Area >= criteria.MinArea.Value);
            }

            return await Sort(query, criteria.SortBy)
                .ThenBy(p => p.Id)
                .ProjectTo<TDto>(_mapping)
                .ToPagedAsync(criteria.Page, criteria.PageSize, cancellationToken);
        }

        public async Task<List<TDto>> GetRecentAsync<TDto>(int count, CancellationToken cancellationToken = default)
        {
            return await Set.AsNoTracking()
                .OrderByDescending(p => p.CreatedOn)
                .Take(count)
                .ProjectTo<TDto>(_mapping)
                .ToListAsync(cancellationToken);
        }

        public async Task<TDto?> GetAsync<TDto>(int id, CancellationToken cancellationToken = default)
        {
            return await Set.AsNoTracking()
                .Where(p => p.Id == id)
                .ProjectTo<TDto>(_mapping)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<Property?> FindWithImagesAsync(int id, CancellationToken cancellationToken = default)
        {
            return await Set
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        }

        public async Task<string?> GetOwnerUserIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await Set.AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => p.Agent.UserId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
        {
            return await Set.AnyAsync(p => p.Id == id, cancellationToken);
        }

        public async Task<bool> AgentHasPropertiesAsync(int agentId, CancellationToken cancellationToken = default)
        {
            return await Set.AnyAsync(p => p.AgentId == agentId, cancellationToken);
        }

        public async Task<int> CountAsync(PropertyStatus? status, ListingType? listingType, CancellationToken cancellationToken = default)
        {
            IQueryable<Property> query = Set;

            if (status.HasValue)
            {
                query = query.Where(p => p.Status == status.Value);
            }

            if (listingType.HasValue)
            {
                query = query.Where(p => p.ListingType == listingType.Value);
            }

            return await query.CountAsync(cancellationToken);
        }

        public async Task<List<PropertyStatusCount>> GetStatusCountsAsync(CancellationToken cancellationToken = default)
        {
            return await Set
                .GroupBy(p => p.Status)
                .Select(g => new PropertyStatusCount
                {
                    Status = g.Key,
                    Count = g.Count()
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<List<CityPropertyCount>> GetCityCountsAsync(CancellationToken cancellationToken = default)
        {
            return await Set.AsNoTracking()
                .GroupBy(p => p.Location.City)
                .Select(g => new CityPropertyCount
                {
                    City = g.Key,
                    PropertyCount = g.Count()
                })
                .OrderByDescending(c => c.PropertyCount)
                .ThenBy(c => c.City)
                .ToListAsync(cancellationToken);
        }

        private static IOrderedQueryable<Property> Sort(IQueryable<Property> query, string sortBy)
        {
            return sortBy switch
            {
                SortOptions.PriceAsc => query.OrderBy(p => p.Price),
                SortOptions.PriceDesc => query.OrderByDescending(p => p.Price),
                SortOptions.Area => query.OrderByDescending(p => p.Area),
                _ => query.OrderByDescending(p => p.CreatedOn)
            };
        }
    }
}
