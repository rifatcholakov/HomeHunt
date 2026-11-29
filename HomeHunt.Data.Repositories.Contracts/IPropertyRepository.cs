using HomeHunt.Common;
using HomeHunt.Common.Enums;
using HomeHunt.Data.Models;

namespace HomeHunt.Data.Repositories.Contracts
{
    public interface IPropertyRepository : IRepository<Property>
    {
        Task<PagedResponseData<TDto>> SearchAsync<TDto>(PropertySearchCriteria criteria, CancellationToken cancellationToken = default);

        Task<List<TDto>> GetRecentAsync<TDto>(int count, CancellationToken cancellationToken = default);

        /// <summary>Reads one property as the requested read model.</summary>
        Task<TDto?> GetAsync<TDto>(int id, CancellationToken cancellationToken = default);

        /// <summary>Loads one property with its images so it can be changed or removed.</summary>
        Task<Property?> FindWithImagesAsync(int id, CancellationToken cancellationToken = default);

        Task<string?> GetOwnerUserIdAsync(int id, CancellationToken cancellationToken = default);

        Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);

        Task<bool> AgentHasPropertiesAsync(int agentId, CancellationToken cancellationToken = default);

        /// <summary>Counts properties, optionally only those with the given status and/or listing type.</summary>
        Task<int> CountAsync(PropertyStatus? status, ListingType? listingType, CancellationToken cancellationToken = default);

        Task<List<PropertyStatusCount>> GetStatusCountsAsync(CancellationToken cancellationToken = default);

        Task<List<CityPropertyCount>> GetCityCountsAsync(CancellationToken cancellationToken = default);
    }
}
