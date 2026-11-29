using HomeHunt.Common;
using HomeHunt.Data.Models;

namespace HomeHunt.Data.Repositories.Contracts
{
    public interface ILocationRepository : IRepository<Location>
    {
        Task<PagedResponseData<TDto>> GetPagedAsync<TDto>(int page, int pageSize, CancellationToken cancellationToken = default);

        /// <summary>Reads one location as the requested read model.</summary>
        Task<TDto?> GetAsync<TDto>(int id, CancellationToken cancellationToken = default);

        /// <summary>Reads every location, ordered by city and neighborhood.</summary>
        Task<List<TDto>> GetAllAsync<TDto>(CancellationToken cancellationToken = default);

        Task<List<string>> GetCitiesAsync(CancellationToken cancellationToken = default);

        Task<Location?> FindAsync(int id, CancellationToken cancellationToken = default);

        /// <summary>Loads a location with its properties and their images, so all of it can be removed.</summary>
        Task<Location?> FindWithPropertiesAsync(int id, CancellationToken cancellationToken = default);

        Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);

        Task<bool> ExistsAsync(string city, string neighborhood, int excludeId, CancellationToken cancellationToken = default);

        /// <summary>The city that already uses the postal code, ignoring the location with the given id.</summary>
        Task<string?> GetCityByPostalCodeAsync(string postalCode, int excludeId, CancellationToken cancellationToken = default);
    }
}
