using HomeHunt.Service.Data.Properties.Response;

namespace HomeHunt.Service.Data.Favorites
{
    public interface IFavoriteService
    {
        Task<bool> AddFavoriteAsync(string userId, int propertyId, CancellationToken cancellationToken = default);

        Task RemoveFavoriteAsync(string userId, int propertyId, CancellationToken cancellationToken = default);

        Task<HashSet<int>> GetFavoritePropertyIdsAsync(string userId, CancellationToken cancellationToken = default);

        Task<IEnumerable<GetPropertiesResponseData>> GetFavoritePropertiesAsync(string userId, CancellationToken cancellationToken = default);
    }
}
