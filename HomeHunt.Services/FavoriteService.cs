using AutoMapper;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data.Favorites;
using HomeHunt.Service.Data.Properties.Response;

namespace HomeHunt.Services
{
    public class FavoriteService : IFavoriteService
    {
        private readonly IFavoriteRepository _favorites;
        private readonly IPropertyRepository _properties;
        private readonly IUnitOfWork _unitOfWork;

        public FavoriteService(IFavoriteRepository favorites, IPropertyRepository properties, IUnitOfWork unitOfWork)
        {
            _favorites = favorites;
            _properties = properties;
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> AddFavoriteAsync(string userId, int propertyId, CancellationToken cancellationToken = default)
        {
            if (!await _properties.ExistsAsync(propertyId, cancellationToken))
            {
                return false;
            }

            if (await _favorites.ExistsAsync(userId, propertyId, cancellationToken))
            {
                return true;
            }

            _favorites.Add(new FavoriteProperty
            {
                UserId = userId,
                PropertyId = propertyId,
                CreatedOn = DateTime.Now
            });

            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DataUpdateException ex) when (ex.IsDuplicate)
            {
                return true;
            }

            return true;
        }

        public async Task RemoveFavoriteAsync(string userId, int propertyId, CancellationToken cancellationToken = default)
        {
            FavoriteProperty? favorite = await _favorites.FindAsync(userId, propertyId, cancellationToken);

            if (favorite == null)
            {
                return;
            }

            _favorites.Remove(favorite);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        public async Task<HashSet<int>> GetFavoritePropertyIdsAsync(string userId, CancellationToken cancellationToken = default)
        {
            List<int> ids = await _favorites.GetPropertyIdsAsync(userId, cancellationToken);

            return ids.ToHashSet();
        }

        public async Task<IEnumerable<GetPropertiesResponseData>> GetFavoritePropertiesAsync(string userId, CancellationToken cancellationToken = default)
        {
            return await _favorites.GetPropertiesAsync<GetPropertiesResponseData>(userId, cancellationToken);
        }
    }
}
