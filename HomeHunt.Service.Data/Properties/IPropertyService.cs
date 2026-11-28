using HomeHunt.Common;
using HomeHunt.Service.Data.Properties.Request;
using HomeHunt.Service.Data.Properties.Response;

namespace HomeHunt.Service.Data.Properties
{
    public interface IPropertyService
    {
        Task<PagedResponseData<GetPropertiesResponseData>> SearchPropertiesAsync(SearchPropertiesRequestData request, CancellationToken cancellationToken = default);

        Task<IEnumerable<GetPropertiesResponseData>> GetRecentPropertiesAsync(int count, CancellationToken cancellationToken = default);

        Task<int> CountAvailablePropertiesAsync(CancellationToken cancellationToken = default);

        Task<int> CountAvailablePropertiesForSaleAsync(CancellationToken cancellationToken = default);

        Task<int> CountAvailablePropertiesForRentAsync(CancellationToken cancellationToken = default);

        Task<GetPropertyDetailsResponseData?> GetPropertyDetailsAsync(int id, CancellationToken cancellationToken = default);

        Task<GetPropertyForEditResponseData?> GetPropertyForEditAsync(int id, CancellationToken cancellationToken = default);

        Task<string?> GetOwnerUserIdAsync(int propertyId, CancellationToken cancellationToken = default);

        Task<OperationResponseData> CreatePropertyAsync(SavePropertyRequestData request, CancellationToken cancellationToken = default);

        Task<OperationResponseData> UpdatePropertyAsync(int id, UpdatePropertyRequestData request, CancellationToken cancellationToken = default);

        Task<bool> DeletePropertyAsync(int id, CancellationToken cancellationToken = default);
    }
}
