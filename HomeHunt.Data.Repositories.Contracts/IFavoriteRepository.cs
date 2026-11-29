using HomeHunt.Data.Models;

namespace HomeHunt.Data.Repositories.Contracts
{
    public interface IFavoriteRepository : IRepository<FavoriteProperty>
    {
        Task<bool> ExistsAsync(string userId, int propertyId, CancellationToken cancellationToken = default);

        Task<FavoriteProperty?> FindAsync(string userId, int propertyId, CancellationToken cancellationToken = default);

        Task<List<int>> GetPropertyIdsAsync(string userId, CancellationToken cancellationToken = default);

        /// <summary>Reads the properties a user saved, most recently saved first.</summary>
        Task<List<TDto>> GetPropertiesAsync<TDto>(string userId, CancellationToken cancellationToken = default);
    }
}
