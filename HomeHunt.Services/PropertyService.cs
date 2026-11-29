using AutoMapper;
using HomeHunt.Common;
using HomeHunt.Common.Enums;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Properties;
using HomeHunt.Service.Data.Properties.Request;
using HomeHunt.Service.Data.Properties.Response;
using static HomeHunt.Common.ValidationConstants.Property;

namespace HomeHunt.Services
{
    public class PropertyService : IPropertyService
    {
        private readonly IPropertyRepository _properties;
        private readonly IRepository<PropertyImage> _propertyImages;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPropertyImageManager _images;
        private readonly IMapper _mapper;

        public PropertyService(
            IPropertyRepository properties,
            IRepository<PropertyImage> propertyImages,
            IUnitOfWork unitOfWork,
            IPropertyImageManager images,
            IMapper mapper)
        {
            _properties = properties;
            _propertyImages = propertyImages;
            _unitOfWork = unitOfWork;
            _images = images;
            _mapper = mapper;
        }

        public async Task<PagedResponseData<GetPropertiesResponseData>> SearchPropertiesAsync(SearchPropertiesRequestData request, CancellationToken cancellationToken = default)
        {
            return await _properties.SearchAsync<GetPropertiesResponseData>(_mapper.Map<PropertySearchCriteria>(request), cancellationToken);
        }

        public async Task<IEnumerable<GetPropertiesResponseData>> GetRecentPropertiesAsync(int count, CancellationToken cancellationToken = default)
        {
            return await _properties.GetRecentAsync<GetPropertiesResponseData>(count, cancellationToken);
        }

        public async Task<int> CountAvailablePropertiesAsync(CancellationToken cancellationToken = default)
        {
            return await _properties.CountAsync(PropertyStatus.Available, null, cancellationToken);
        }

        public async Task<int> CountAvailablePropertiesForSaleAsync(CancellationToken cancellationToken = default)
        {
            return await _properties.CountAsync(PropertyStatus.Available, ListingType.Sale, cancellationToken);
        }

        public async Task<int> CountAvailablePropertiesForRentAsync(CancellationToken cancellationToken = default)
        {
            return await _properties.CountAsync(PropertyStatus.Available, ListingType.Rent, cancellationToken);
        }

        public async Task<OperationResponseData> CreatePropertyAsync(SavePropertyRequestData request, CancellationToken cancellationToken = default)
        {
            OperationResponseData response = new OperationResponseData();

            if (request.NewImages.Count > MaxImagesPerProperty)
            {
                response.Errors.Add(TooManyImagesMessage());
                return response;
            }

            Property property = _mapper.Map<Property>(request);
            property.CreatedOn = DateTime.Now;

            ImageUploadBatch uploaded = await _images.UploadAsync(request.NewImages, cancellationToken);

            if (uploaded.Error != null)
            {
                await _images.DeleteFromStorageAsync(uploaded.Images);
                response.Errors.Add(uploaded.Error);
                return response;
            }

            foreach (PropertyImage image in _images.Arrange(new List<PropertyImage>(), uploaded.Images, request.ImageOrder))
            {
                property.Images.Add(image);
            }

            _properties.Add(property);

            await SaveOrRollBackUploadsAsync(uploaded.Images, cancellationToken);

            response.Succeeded = true;
            return response;
        }

        public async Task<GetPropertyForEditResponseData?> GetPropertyForEditAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _properties.GetAsync<GetPropertyForEditResponseData>(id, cancellationToken);
        }

        public async Task<OperationResponseData> UpdatePropertyAsync(int id, UpdatePropertyRequestData request, CancellationToken cancellationToken = default)
        {
            OperationResponseData response = new OperationResponseData();

            Property? property = await _properties.FindWithImagesAsync(id, cancellationToken);

            if (property == null)
            {
                response.NotFound = true;
                return response;
            }

            List<PropertyImage> removed = property.Images
                .Where(image => request.RemoveImageIds.Contains(image.Id))
                .ToList();

            List<PropertyImage> kept = property.Images.Except(removed).ToList();

            if (kept.Count + request.NewImages.Count > MaxImagesPerProperty)
            {
                response.Errors.Add(TooManyImagesMessage());
                return response;
            }

            ImageUploadBatch uploaded = await _images.UploadAsync(request.NewImages, cancellationToken);

            if (uploaded.Error != null)
            {
                await _images.DeleteFromStorageAsync(uploaded.Images);
                response.Errors.Add(uploaded.Error);
                return response;
            }

            _mapper.Map(request, property);

            _propertyImages.Remove(removed);

            foreach (PropertyImage image in _images.Arrange(kept, uploaded.Images, request.ImageOrder).Except(kept))
            {
                property.Images.Add(image);
            }

            await SaveOrRollBackUploadsAsync(uploaded.Images, cancellationToken);
            await _images.DeleteFromStorageAsync(removed);

            response.Succeeded = true;
            return response;
        }

        public async Task<bool> DeletePropertyAsync(int id, CancellationToken cancellationToken = default)
        {
            Property? property = await _properties.FindWithImagesAsync(id, cancellationToken);

            if (property == null)
            {
                return false;
            }

            List<PropertyImage> images = property.Images.ToList();

            _properties.Remove(property);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _images.DeleteFromStorageAsync(images);

            return true;
        }

        public async Task<string?> GetOwnerUserIdAsync(int propertyId, CancellationToken cancellationToken = default)
        {
            return await _properties.GetOwnerUserIdAsync(propertyId, cancellationToken);
        }

        public async Task<GetPropertyDetailsResponseData?> GetPropertyDetailsAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _properties.GetAsync<GetPropertyDetailsResponseData>(id, cancellationToken);
        }

        private static string TooManyImagesMessage()
        {
            return string.Format(Messages.Property.ImagesTooManyMessage, MaxImagesPerProperty);
        }

        private async Task SaveOrRollBackUploadsAsync(List<PropertyImage> uploaded, CancellationToken cancellationToken)
        {
            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                await _images.DeleteFromStorageAsync(uploaded);
                throw;
            }
        }
    }
}
