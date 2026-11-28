using HomeHunt.Common;
using HomeHunt.Service.Data.Locations.Request;
using HomeHunt.Service.Data.Locations.Response;

namespace HomeHunt.Service.Data.Locations
{
    public interface ILocationService
    {
        Task<PagedResponseData<GetAllLocationsResponseData>> GetAllLocationsAsync(int page, int pageSize, CancellationToken cancellationToken = default);

        Task<GetLocationDetailsResponseData?> GetLocationDetailsAsync(int id, CancellationToken cancellationToken = default);

        Task<bool> LocationExistsAsync(int id, CancellationToken cancellationToken = default);

        Task<bool> LocationExistsAsync(string city, string neighborhood, int excludeId = 0, CancellationToken cancellationToken = default);

        Task<IEnumerable<GetLocationOptionsResponseData>> GetLocationOptionsAsync(CancellationToken cancellationToken = default);

        Task<IEnumerable<string>> GetCitiesAsync(CancellationToken cancellationToken = default);

        Task<IEnumerable<GetCityCountsResponseData>> GetCityCountsAsync(CancellationToken cancellationToken = default);

        Task<string?> GetCityByPostalCodeAsync(string postalCode, int excludeId = 0, CancellationToken cancellationToken = default);

        Task<GetLocationForEditResponseData?> GetLocationForEditAsync(int id, CancellationToken cancellationToken = default);

        Task<OperationResponseData> CreateLocationAsync(SaveLocationRequestData request, CancellationToken cancellationToken = default);

        Task<OperationResponseData> UpdateLocationAsync(int id, SaveLocationRequestData request, CancellationToken cancellationToken = default);

        Task<bool> DeleteLocationAsync(int id, CancellationToken cancellationToken = default);
    }
}
