using HomeHunt.Common;
using HomeHunt.Common.Enums;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Images.Request;
using HomeHunt.Service.Data.Properties.Request;
using HomeHunt.Service.Data.Properties.Response;
using HomeHunt.Services;
using HomeHunt.Tests.TestSupport;
using Moq;
using static HomeHunt.Common.ValidationConstants.Property;

namespace HomeHunt.Tests.Services
{
    public class PropertyServiceTests
    {
        private const int PropertyId = 14;
        private const string OwnerId = "c4a9e7d2-18b3-4f65-a0d1-6e2b8f93c7a5";
        private const string UploadedPublicId = "homehunt/properties/3f9a1c";
        private const string UploadError = "Image upload failed: file is larger than 10 MB";

        private readonly Mock<IPropertyRepository> _properties = new Mock<IPropertyRepository>();
        private readonly Mock<IRepository<PropertyImage>> _propertyImages = new Mock<IRepository<PropertyImage>>();
        private readonly Mock<IUnitOfWork> _unitOfWork = new Mock<IUnitOfWork>();
        private readonly Mock<IPropertyImageManager> _images = new Mock<IPropertyImageManager>();
        private readonly PropertyService _service;

        public PropertyServiceTests()
        {
            _images.Setup(i => i.Arrange(It.IsAny<IEnumerable<PropertyImage>>(), It.IsAny<IReadOnlyList<PropertyImage>>(), It.IsAny<IReadOnlyList<ImageOrderRequestData>>()))
                .Returns<IEnumerable<PropertyImage>, IReadOnlyList<PropertyImage>, IReadOnlyList<ImageOrderRequestData>>((kept, uploaded, _) => kept.Concat(uploaded).ToList());

            _service = new PropertyService(_properties.Object, _propertyImages.Object, _unitOfWork.Object, _images.Object, TestMapper.Mapper);
        }

        private static List<ImageUploadRequestData> Files(int count)
        {
            return Enumerable.Range(0, count).Select(i => new ImageUploadRequestData { FileName = "photo" + (i + 1) + ".jpg", Content = Stream.Null }).ToList();
        }

        private static SavePropertyRequestData Request(int newImages = 0)
        {
            return new SavePropertyRequestData
            {
                Title = "Two-bedroom apartment in Lozenets",
                Description = "Bright two-bedroom apartment close to the metro, recently renovated, with a parking space.",
                Price = 185000,
                Area = 82,
                Bedrooms = 2,
                Bathrooms = 1,
                PropertyType = PropertyType.Apartment,
                ListingType = ListingType.Sale,
                Status = PropertyStatus.Available,
                LocationId = 3,
                AgentId = 4,
                NewImages = Files(newImages)
            };
        }

        private static UpdatePropertyRequestData UpdateRequest(int newImages = 0, params int[] remove)
        {
            return new UpdatePropertyRequestData
            {
                Title = "House with garden near Vitosha",
                Description = "Detached house with a large garden and a view of Vitosha, available for long-term rent.",
                Price = 1800,
                Area = 140,
                Bedrooms = 3,
                Bathrooms = 2,
                PropertyType = PropertyType.House,
                ListingType = ListingType.Rent,
                Status = PropertyStatus.Reserved,
                LocationId = 5,
                AgentId = 6,
                NewImages = Files(newImages),
                RemoveImageIds = remove.ToList()
            };
        }

        [Fact]
        public async Task Search_MapsCriteria()
        {
            PropertySearchCriteria? criteria = null;
            PagedResponseData<GetPropertiesResponseData> page = new PagedResponseData<GetPropertiesResponseData>();
            _properties.Setup(p => p.SearchAsync<GetPropertiesResponseData>(It.IsAny<PropertySearchCriteria>(), It.IsAny<CancellationToken>()))
                .Callback<PropertySearchCriteria, CancellationToken>((c, _) => criteria = c)
                .ReturnsAsync(page);

            PagedResponseData<GetPropertiesResponseData> result = await _service.SearchPropertiesAsync(new SearchPropertiesRequestData
            {
                City = "Plovdiv",
                PropertyType = PropertyType.House,
                ListingType = ListingType.Rent,
                MinPrice = 500,
                MaxPrice = 1500,
                MinBedrooms = 3,
                MinArea = 80,
                SortBy = SortOptions.PriceAsc,
                Page = 3,
                PageSize = 6
            });

            Assert.Same(page, result);
            Assert.Equal("Plovdiv", criteria!.City);
            Assert.Equal(PropertyType.House, criteria.PropertyType);
            Assert.Equal(ListingType.Rent, criteria.ListingType);
            Assert.Equal(500, criteria.MinPrice);
            Assert.Equal(1500, criteria.MaxPrice);
            Assert.Equal(3, criteria.MinBedrooms);
            Assert.Equal(80, criteria.MinArea);
            Assert.Equal(SortOptions.PriceAsc, criteria.SortBy);
            Assert.Equal(3, criteria.Page);
            Assert.Equal(6, criteria.PageSize);
        }

        [Fact]
        public async Task Reads_UseRepository()
        {
            List<GetPropertiesResponseData> recent = new List<GetPropertiesResponseData>();
            GetPropertyForEditResponseData forEdit = new GetPropertyForEditResponseData();
            GetPropertyDetailsResponseData details = new GetPropertyDetailsResponseData();
            _properties.Setup(p => p.GetRecentAsync<GetPropertiesResponseData>(4, It.IsAny<CancellationToken>())).ReturnsAsync(recent);
            _properties.Setup(p => p.GetAsync<GetPropertyForEditResponseData>(PropertyId, It.IsAny<CancellationToken>())).ReturnsAsync(forEdit);
            _properties.Setup(p => p.GetAsync<GetPropertyDetailsResponseData>(PropertyId, It.IsAny<CancellationToken>())).ReturnsAsync(details);
            _properties.Setup(p => p.GetOwnerUserIdAsync(PropertyId, It.IsAny<CancellationToken>())).ReturnsAsync(OwnerId);

            Assert.Same(recent, await _service.GetRecentPropertiesAsync(4));
            Assert.Same(forEdit, await _service.GetPropertyForEditAsync(PropertyId));
            Assert.Same(details, await _service.GetPropertyDetailsAsync(PropertyId));
            Assert.Equal(OwnerId, await _service.GetOwnerUserIdAsync(PropertyId));
        }

        [Fact]
        public async Task Counts_UseFilters()
        {
            _properties.Setup(p => p.CountAsync(PropertyStatus.Available, null, It.IsAny<CancellationToken>())).ReturnsAsync(23);
            _properties.Setup(p => p.CountAsync(PropertyStatus.Available, ListingType.Sale, It.IsAny<CancellationToken>())).ReturnsAsync(14);
            _properties.Setup(p => p.CountAsync(PropertyStatus.Available, ListingType.Rent, It.IsAny<CancellationToken>())).ReturnsAsync(9);

            Assert.Equal(23, await _service.CountAvailablePropertiesAsync());
            Assert.Equal(14, await _service.CountAvailablePropertiesForSaleAsync());
            Assert.Equal(9, await _service.CountAvailablePropertiesForRentAsync());
        }

        [Fact]
        public async Task Create_TooManyImagesRejected()
        {
            OperationResponseData result = await _service.CreatePropertyAsync(Request(MaxImagesPerProperty + 1));

            Assert.False(result.Succeeded);
            Assert.Equal(string.Format(Messages.Property.ImagesTooManyMessage, MaxImagesPerProperty), Assert.Single(result.Errors));
            _images.Verify(i => i.UploadAsync(It.IsAny<IReadOnlyCollection<ImageUploadRequestData>>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Create_UploadFailureCleansUp()
        {
            List<PropertyImage> uploaded = new List<PropertyImage> { new PropertyImage { PublicId = UploadedPublicId } };
            _images.Setup(i => i.UploadAsync(It.IsAny<IReadOnlyCollection<ImageUploadRequestData>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ImageUploadBatch(uploaded, UploadError));

            OperationResponseData result = await _service.CreatePropertyAsync(Request(2));

            Assert.False(result.Succeeded);
            Assert.Equal(UploadError, Assert.Single(result.Errors));
            _images.Verify(i => i.DeleteFromStorageAsync(uploaded), Times.Once);
            _properties.Verify(p => p.Add(It.IsAny<Property>()), Times.Never);
        }

        [Fact]
        public async Task Create_SavesProperty()
        {
            List<PropertyImage> uploaded = new List<PropertyImage> { new PropertyImage { PublicId = UploadedPublicId } };
            _images.Setup(i => i.UploadAsync(It.IsAny<IReadOnlyCollection<ImageUploadRequestData>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ImageUploadBatch(uploaded, null));
            Property? added = null;
            _properties.Setup(p => p.Add(It.IsAny<Property>())).Callback<Property>(p => added = p);
            DateTime before = DateTime.Now.AddSeconds(-1);

            OperationResponseData result = await _service.CreatePropertyAsync(Request(1));

            Assert.True(result.Succeeded);
            Assert.Equal("Two-bedroom apartment in Lozenets", added!.Title);
            Assert.Equal(3, added.LocationId);
            Assert.Equal(4, added.AgentId);
            Assert.True(added.CreatedOn >= before);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Create_AttachesUploadedImages()
        {
            List<PropertyImage> uploaded = new List<PropertyImage> { new PropertyImage { PublicId = UploadedPublicId } };
            _images.Setup(i => i.UploadAsync(It.IsAny<IReadOnlyCollection<ImageUploadRequestData>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ImageUploadBatch(uploaded, null));
            Property? added = null;
            _properties.Setup(p => p.Add(It.IsAny<Property>())).Callback<Property>(p => added = p);

            await _service.CreatePropertyAsync(Request(1));

            Assert.Equal(UploadedPublicId, Assert.Single(added!.Images).PublicId);
        }

        [Fact]
        public async Task Create_SaveFailureCleansUp()
        {
            List<PropertyImage> uploaded = new List<PropertyImage> { new PropertyImage { PublicId = UploadedPublicId } };
            _images.Setup(i => i.UploadAsync(It.IsAny<IReadOnlyCollection<ImageUploadRequestData>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ImageUploadBatch(uploaded, null));
            _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new DataUpdateException("Could not save property", new Exception("Connection lost")));

            await Assert.ThrowsAsync<DataUpdateException>(() => _service.CreatePropertyAsync(Request(1)));

            _images.Verify(i => i.DeleteFromStorageAsync(uploaded), Times.Once);
        }

        [Fact]
        public async Task Update_UnknownPropertyReturnsNotFound()
        {
            OperationResponseData result = await _service.UpdatePropertyAsync(PropertyId, UpdateRequest());

            Assert.True(result.NotFound);
        }

        [Fact]
        public async Task Update_TooManyImagesRejected()
        {
            Property property = new Property
            {
                Id = PropertyId,
                Images = Enumerable.Range(1, MaxImagesPerProperty).Select(i => new PropertyImage { Id = i }).ToList()
            };
            _properties.Setup(p => p.FindWithImagesAsync(PropertyId, It.IsAny<CancellationToken>())).ReturnsAsync(property);

            OperationResponseData result = await _service.UpdatePropertyAsync(PropertyId, UpdateRequest(newImages: 2, remove: 1));

            Assert.False(result.Succeeded);
            Assert.Equal(string.Format(Messages.Property.ImagesTooManyMessage, MaxImagesPerProperty), Assert.Single(result.Errors));
        }

        [Fact]
        public async Task Update_UploadFailureCleansUp()
        {
            _properties.Setup(p => p.FindWithImagesAsync(PropertyId, It.IsAny<CancellationToken>())).ReturnsAsync(new Property { Id = PropertyId });
            List<PropertyImage> uploaded = new List<PropertyImage> { new PropertyImage { PublicId = UploadedPublicId } };
            _images.Setup(i => i.UploadAsync(It.IsAny<IReadOnlyCollection<ImageUploadRequestData>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ImageUploadBatch(uploaded, UploadError));

            OperationResponseData result = await _service.UpdatePropertyAsync(PropertyId, UpdateRequest(newImages: 1));

            Assert.Equal(UploadError, Assert.Single(result.Errors));
            _images.Verify(i => i.DeleteFromStorageAsync(uploaded), Times.Once);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Update_ChangesPropertyFields()
        {
            DateTime createdOn = new DateTime(2024, 3, 18);
            Property property = new Property
            {
                Id = PropertyId,
                CreatedOn = createdOn,
                Images = new List<PropertyImage> { new PropertyImage { Id = 1, PublicId = "homehunt/properties/8d2b7f" } }
            };
            _properties.Setup(p => p.FindWithImagesAsync(PropertyId, It.IsAny<CancellationToken>())).ReturnsAsync(property);
            _images.Setup(i => i.UploadAsync(It.IsAny<IReadOnlyCollection<ImageUploadRequestData>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ImageUploadBatch(new List<PropertyImage> { new PropertyImage { PublicId = "homehunt/properties/91c4ba" } }, null));

            OperationResponseData result = await _service.UpdatePropertyAsync(PropertyId, UpdateRequest(newImages: 1));

            Assert.True(result.Succeeded);
            Assert.Equal("House with garden near Vitosha", property.Title);
            Assert.Equal(PropertyType.House, property.PropertyType);
            Assert.Equal(5, property.LocationId);
            Assert.Equal(createdOn, property.CreatedOn);
            Assert.Equal(PropertyId, property.Id);
        }

        [Fact]
        public async Task Update_SwapsImages()
        {
            PropertyImage keep = new PropertyImage { Id = 1, PublicId = "homehunt/properties/8d2b7f" };
            PropertyImage drop = new PropertyImage { Id = 2, PublicId = "homehunt/properties/e53a10" };
            Property property = new Property { Id = PropertyId, Images = new List<PropertyImage> { keep, drop } };
            _properties.Setup(p => p.FindWithImagesAsync(PropertyId, It.IsAny<CancellationToken>())).ReturnsAsync(property);
            PropertyImage added = new PropertyImage { PublicId = "homehunt/properties/91c4ba" };
            _images.Setup(i => i.UploadAsync(It.IsAny<IReadOnlyCollection<ImageUploadRequestData>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ImageUploadBatch(new List<PropertyImage> { added }, null));

            await _service.UpdatePropertyAsync(PropertyId, UpdateRequest(newImages: 1, remove: 2));

            Assert.Contains(added, property.Images);
            _propertyImages.Verify(r => r.Remove(It.Is<IEnumerable<PropertyImage>>(images => images.Single() == drop)), Times.Once);
            _images.Verify(i => i.DeleteFromStorageAsync(It.Is<IEnumerable<PropertyImage>>(images => images.Single() == drop)), Times.Once);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Update_SaveFailureKeepsOldFiles()
        {
            PropertyImage drop = new PropertyImage { Id = 2, PublicId = "homehunt/properties/e53a10" };
            _properties.Setup(p => p.FindWithImagesAsync(PropertyId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Property { Id = PropertyId, Images = new List<PropertyImage> { drop } });
            List<PropertyImage> uploaded = new List<PropertyImage> { new PropertyImage { PublicId = "homehunt/properties/91c4ba" } };
            _images.Setup(i => i.UploadAsync(It.IsAny<IReadOnlyCollection<ImageUploadRequestData>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ImageUploadBatch(uploaded, null));
            _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new DataUpdateException("Could not save property", new Exception("Connection lost")));

            await Assert.ThrowsAsync<DataUpdateException>(() => _service.UpdatePropertyAsync(PropertyId, UpdateRequest(newImages: 1, remove: 2)));

            _images.Verify(i => i.DeleteFromStorageAsync(uploaded), Times.Once);
            _images.Verify(i => i.DeleteFromStorageAsync(It.Is<IEnumerable<PropertyImage>>(images => images.Contains(drop))), Times.Never);
        }

        [Fact]
        public async Task Delete_UnknownPropertyReturnsFalse()
        {
            Assert.False(await _service.DeletePropertyAsync(PropertyId));
        }

        [Fact]
        public async Task Delete_RemovesPropertyAndImages()
        {
            PropertyImage image = new PropertyImage { PublicId = UploadedPublicId };
            Property property = new Property { Id = PropertyId, Images = new List<PropertyImage> { image } };
            _properties.Setup(p => p.FindWithImagesAsync(PropertyId, It.IsAny<CancellationToken>())).ReturnsAsync(property);

            Assert.True(await _service.DeletePropertyAsync(PropertyId));

            _properties.Verify(p => p.Remove(property), Times.Once);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _images.Verify(i => i.DeleteFromStorageAsync(It.Is<IEnumerable<PropertyImage>>(images => images.Single() == image)), Times.Once);
        }
    }
}
