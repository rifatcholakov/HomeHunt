using HomeHunt.Common;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Locations.Request;
using HomeHunt.Service.Data.Locations.Response;
using HomeHunt.Services;
using HomeHunt.Tests.TestSupport;
using Moq;

namespace HomeHunt.Tests.Services
{
    public class LocationServiceTests
    {
        private readonly Mock<ILocationRepository> _locations = new Mock<ILocationRepository>();
        private readonly Mock<IPropertyRepository> _properties = new Mock<IPropertyRepository>();
        private readonly Mock<IUnitOfWork> _unitOfWork = new Mock<IUnitOfWork>();
        private readonly Mock<IPropertyImageManager> _images = new Mock<IPropertyImageManager>();
        private readonly LocationService _service;

        public LocationServiceTests()
        {
            _service = new LocationService(_locations.Object, _properties.Object, _unitOfWork.Object, _images.Object, TestMapper.Mapper);
        }

        private static SaveLocationRequestData Request(string city = "sofia", string neighborhood = "lozenets", string postalCode = "1164")
        {
            return new SaveLocationRequestData { City = city, Neighborhood = neighborhood, PostalCode = postalCode };
        }

        private static DataUpdateException DuplicateLocation()
        {
            return new DataUpdateException("Duplicate value in unique index", new Exception("IX_Locations_City_Neighborhood")) { IsDuplicate = true };
        }

        [Fact]
        public async Task Reads_ReturnLocationData()
        {
            PagedResponseData<GetAllLocationsResponseData> page = new PagedResponseData<GetAllLocationsResponseData>();
            GetLocationDetailsResponseData details = new GetLocationDetailsResponseData { Id = 12 };
            GetLocationForEditResponseData forEdit = new GetLocationForEditResponseData { Id = 12 };
            List<GetLocationOptionsResponseData> options = new List<GetLocationOptionsResponseData>
            {
                new GetLocationOptionsResponseData { Id = 12 }
            };
            _locations.Setup(r => r.GetPagedAsync<GetAllLocationsResponseData>(2, 10, It.IsAny<CancellationToken>())).ReturnsAsync(page);
            _locations.Setup(r => r.GetAsync<GetLocationDetailsResponseData>(12, It.IsAny<CancellationToken>())).ReturnsAsync(details);
            _locations.Setup(r => r.GetAsync<GetLocationForEditResponseData>(12, It.IsAny<CancellationToken>())).ReturnsAsync(forEdit);
            _locations.Setup(r => r.GetAllAsync<GetLocationOptionsResponseData>(It.IsAny<CancellationToken>())).ReturnsAsync(options);

            Assert.Same(page, await _service.GetAllLocationsAsync(2, 10));
            Assert.Same(details, await _service.GetLocationDetailsAsync(12));
            Assert.Same(forEdit, await _service.GetLocationForEditAsync(12));
            Assert.Same(options, await _service.GetLocationOptionsAsync());
        }

        [Fact]
        public async Task Reads_ReturnLookups()
        {
            _locations.Setup(r => r.GetCitiesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new List<string> { "Plovdiv", "Sofia", "Varna" });
            _locations.Setup(r => r.ExistsAsync(12, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            _locations.Setup(r => r.ExistsAsync("Varna", "Sea Garden", 5, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            _locations.Setup(r => r.GetCityByPostalCodeAsync("9000", 5, It.IsAny<CancellationToken>())).ReturnsAsync("Varna");

            Assert.Equal(new[] { "Plovdiv", "Sofia", "Varna" }, await _service.GetCitiesAsync());
            Assert.True(await _service.LocationExistsAsync(12));
            Assert.True(await _service.LocationExistsAsync("Varna", "Sea Garden", 5));
            Assert.Equal("Varna", await _service.GetCityByPostalCodeAsync("9000", 5));
        }

        [Fact]
        public async Task GetCityCounts_MapsCounts()
        {
            _properties.Setup(r => r.GetCityCountsAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<CityPropertyCount> { new CityPropertyCount { City = "Burgas", PropertyCount = 11 } });

            IEnumerable<GetCityCountsResponseData> counts = await _service.GetCityCountsAsync();

            GetCityCountsResponseData count = Assert.Single(counts);
            Assert.Equal("Burgas", count.City);
            Assert.Equal(11, count.PropertyCount);
        }

        [Fact]
        public async Task Create_CapitalizesAndSaves()
        {
            Location? added = null;
            _locations.Setup(r => r.Add(It.IsAny<Location>())).Callback<Location>(l => added = l);

            OperationResponseData result = await _service.CreateLocationAsync(Request("plovdiv", "center", "4000"));

            Assert.True(result.Succeeded);
            Assert.Equal("Plovdiv", added!.City);
            Assert.Equal("Center", added.Neighborhood);
            Assert.Equal("4000", added.PostalCode);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Create_DuplicateReturnsError()
        {
            _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(DuplicateLocation());

            OperationResponseData result = await _service.CreateLocationAsync(Request());

            Assert.False(result.Succeeded);
            Assert.Equal(Messages.Location.AlreadyExistsMessage, Assert.Single(result.Errors));
            _locations.Verify(r => r.Remove(It.IsAny<Location>()), Times.Once);
        }

        [Fact]
        public async Task Create_OtherFailuresThrow()
        {
            _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new DataUpdateException("Database is unavailable", new Exception("Timeout expired")));

            await Assert.ThrowsAsync<DataUpdateException>(() => _service.CreateLocationAsync(Request()));
        }

        [Fact]
        public async Task Update_UnknownLocationReturnsNotFound()
        {
            OperationResponseData result = await _service.UpdateLocationAsync(15, Request());

            Assert.True(result.NotFound);
            Assert.False(result.Succeeded);
        }

        [Fact]
        public async Task Update_MapsRequest()
        {
            Location location = new Location { Id = 15, City = "Burgas", Neighborhood = "Sarafovo", PostalCode = "8010" };
            _locations.Setup(r => r.FindAsync(15, It.IsAny<CancellationToken>())).ReturnsAsync(location);

            OperationResponseData result = await _service.UpdateLocationAsync(15, Request("varna", "sea garden", "9000"));

            Assert.True(result.Succeeded);
            Assert.Equal("Varna", location.City);
            Assert.Equal("Sea garden", location.Neighborhood);
            Assert.Equal("9000", location.PostalCode);
            Assert.Equal(15, location.Id);
        }

        [Fact]
        public async Task Update_DuplicateReturnsError()
        {
            _locations.Setup(r => r.FindAsync(15, It.IsAny<CancellationToken>())).ReturnsAsync(new Location { Id = 15 });
            _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(DuplicateLocation());

            OperationResponseData result = await _service.UpdateLocationAsync(15, Request());

            Assert.False(result.Succeeded);
            Assert.Equal(Messages.Location.AlreadyExistsMessage, Assert.Single(result.Errors));
        }

        [Fact]
        public async Task Delete_UnknownLocationReturnsFalse()
        {
            Assert.False(await _service.DeleteLocationAsync(15));
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Delete_RemovesPropertiesAndImages()
        {
            PropertyImage image = new PropertyImage { PublicId = "homehunt/properties/b72d05" };
            Property property = new Property { Images = new List<PropertyImage> { image } };
            Location location = new Location { Id = 15, Properties = new List<Property> { property } };
            _locations.Setup(r => r.FindWithPropertiesAsync(15, It.IsAny<CancellationToken>())).ReturnsAsync(location);

            bool deleted = await _service.DeleteLocationAsync(15);

            Assert.True(deleted);
            _properties.Verify(r => r.Remove(location.Properties), Times.Once);
            _locations.Verify(r => r.Remove(location), Times.Once);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _images.Verify(i => i.DeleteFromStorageAsync(It.Is<IEnumerable<PropertyImage>>(images => images.Single() == image)), Times.Once);
        }
    }
}
