using AutoMapper;
using HomeHunt.Common;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Locations;
using HomeHunt.Service.Data.Locations.Request;
using HomeHunt.Service.Data.Locations.Response;

namespace HomeHunt.Services
{
    public class LocationService : ILocationService
    {
        private readonly ILocationRepository _locations;
        private readonly IPropertyRepository _properties;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPropertyImageManager _images;
        private readonly IMapper _mapper;

        public LocationService(
            ILocationRepository locations,
            IPropertyRepository properties,
            IUnitOfWork unitOfWork,
            IPropertyImageManager images,
            IMapper mapper)
        {
            _locations = locations;
            _properties = properties;
            _unitOfWork = unitOfWork;
            _images = images;
            _mapper = mapper;
        }

        public async Task<PagedResponseData<GetAllLocationsResponseData>> GetAllLocationsAsync(int page, int pageSize, CancellationToken cancellationToken = default)
        {
            return await _locations.GetPagedAsync<GetAllLocationsResponseData>(page, pageSize, cancellationToken);
        }

        public async Task<GetLocationDetailsResponseData?> GetLocationDetailsAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _locations.GetAsync<GetLocationDetailsResponseData>(id, cancellationToken);
        }

        public async Task<IEnumerable<GetCityCountsResponseData>> GetCityCountsAsync(CancellationToken cancellationToken = default)
        {
            List<CityPropertyCount> counts = await _properties.GetCityCountsAsync(cancellationToken);

            return _mapper.Map<List<GetCityCountsResponseData>>(counts);
        }

        public async Task<bool> LocationExistsAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _locations.ExistsAsync(id, cancellationToken);
        }

        public async Task<IEnumerable<GetLocationOptionsResponseData>> GetLocationOptionsAsync(CancellationToken cancellationToken = default)
        {
            return await _locations.GetAllAsync<GetLocationOptionsResponseData>(cancellationToken);
        }

        public async Task<IEnumerable<string>> GetCitiesAsync(CancellationToken cancellationToken = default)
        {
            return await _locations.GetCitiesAsync(cancellationToken);
        }

        public async Task<bool> LocationExistsAsync(string city, string neighborhood, int excludeId = 0, CancellationToken cancellationToken = default)
        {
            return await _locations.ExistsAsync(city, neighborhood, excludeId, cancellationToken);
        }

        public async Task<string?> GetCityByPostalCodeAsync(string postalCode, int excludeId = 0, CancellationToken cancellationToken = default)
        {
            return await _locations.GetCityByPostalCodeAsync(postalCode, excludeId, cancellationToken);
        }

        public async Task<GetLocationForEditResponseData?> GetLocationForEditAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _locations.GetAsync<GetLocationForEditResponseData>(id, cancellationToken);
        }

        public async Task<bool> DeleteLocationAsync(int id, CancellationToken cancellationToken = default)
        {
            Location? location = await _locations.FindWithPropertiesAsync(id, cancellationToken);

            if (location == null)
            {
                return false;
            }

            List<PropertyImage> images = location.Properties.SelectMany(p => p.Images).ToList();

            _properties.Remove(location.Properties);
            _locations.Remove(location);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _images.DeleteFromStorageAsync(images);

            return true;
        }

        public async Task<OperationResponseData> UpdateLocationAsync(int id, SaveLocationRequestData request, CancellationToken cancellationToken = default)
        {
            OperationResponseData response = new OperationResponseData();

            Location? location = await _locations.FindAsync(id, cancellationToken);

            if (location == null)
            {
                response.NotFound = true;
                return response;
            }

            _mapper.Map(request, location);

            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DataUpdateException ex) when (ex.IsDuplicate)
            {
                response.Errors.Add(Messages.Location.AlreadyExistsMessage);
                return response;
            }

            response.Succeeded = true;
            return response;
        }

        public async Task<OperationResponseData> CreateLocationAsync(SaveLocationRequestData request, CancellationToken cancellationToken = default)
        {
            OperationResponseData response = new OperationResponseData();

            Location location = _mapper.Map<Location>(request);

            _locations.Add(location);

            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DataUpdateException ex) when (ex.IsDuplicate)
            {
                _locations.Remove(location);
                response.Errors.Add(Messages.Location.AlreadyExistsMessage);
                return response;
            }

            response.Succeeded = true;
            return response;
        }
    }
}
