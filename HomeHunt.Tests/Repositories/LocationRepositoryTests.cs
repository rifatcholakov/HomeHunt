using HomeHunt.Common;
using HomeHunt.Common.Enums;
using HomeHunt.Data;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories;
using HomeHunt.Service.Data.Locations.Response;
using HomeHunt.Tests.TestSupport;

namespace HomeHunt.Tests.Repositories
{
    public class LocationRepositoryTests
    {
        private readonly ApplicationDbContext _context = TestDb.Create();
        private readonly LocationRepository _repository;

        public LocationRepositoryTests()
        {
            _repository = new LocationRepository(_context, TestMapper.Configuration);
        }

        [Fact]
        public async Task GetPaged_OrdersByCity()
        {
            _context.AddLocation("Varna", "Sea Garden", "9000");
            _context.AddLocation("Sofia", "Lozenets", "1164");
            _context.AddLocation("Sofia", "Center", "1000");

            PagedResponseData<GetAllLocationsResponseData> page = await _repository.GetPagedAsync<GetAllLocationsResponseData>(1, 2);

            Assert.Equal(new[] { "Center", "Lozenets" }, page.Items.Select(l => l.Neighborhood));
            Assert.Equal(3, page.TotalCount);
            Assert.Equal(2, page.TotalPages);
        }

        [Fact]
        public async Task Get_MapsCounts()
        {
            Agent agent = _context.AddAgent("Maria", "Georgieva", "+359888123456", "maria.g@abv.bg");
            Location location = _context.AddLocation("Sofia", "Lozenets", "1164");
            _context.AddProperty(agent, location, listing: ListingType.Sale, createdOn: new DateTime(2024, 2, 10), title: "Studio near the Lozenets metro");
            _context.AddProperty(agent, location, listing: ListingType.Rent, createdOn: new DateTime(2026, 5, 21), title: "Two-bedroom apartment in Lozenets");
            _context.AddProperty(agent, location, listing: ListingType.Rent, status: PropertyStatus.Rented, title: "Rented office on Cherni Vrah", createdOn: new DateTime(2027, 3, 8));

            GetLocationDetailsResponseData? details = await _repository.GetAsync<GetLocationDetailsResponseData>(location.Id);
            GetLocationForEditResponseData? forEdit = await _repository.GetAsync<GetLocationForEditResponseData>(location.Id);

            Assert.NotNull(details);
            Assert.Equal(3, details.PropertyCount);
            Assert.Equal(1, details.ForSaleCount);
            Assert.Equal(1, details.ForRentCount);
            Assert.Equal("Rented office on Cherni Vrah", details.Properties.First().Title);
            Assert.Equal("Sofia", forEdit!.City);
        }

        [Fact]
        public async Task Get_UnknownId_ReturnsNull()
        {
            Assert.Null(await _repository.GetAsync<GetLocationDetailsResponseData>(999));
        }

        [Fact]
        public async Task GetAll_OptionsText()
        {
            _context.AddLocation("Varna", "Sea Garden", "9000");
            _context.AddLocation("Plovdiv", "Kapana", "4000");

            List<GetLocationOptionsResponseData> options = await _repository.GetAllAsync<GetLocationOptionsResponseData>();

            Assert.Equal(new[] { "Plovdiv, Kapana", "Varna, Sea Garden" }, options.Select(o => o.Text));
        }

        [Fact]
        public async Task GetCities_DistinctSorted()
        {
            _context.AddLocation("Varna", "Sea Garden", "9000");
            _context.AddLocation("Sofia", "Center", "1000");
            _context.AddLocation("Sofia", "Lozenets", "1164");
            _context.AddLocation("Plovdiv", "Kapana", "4000");

            List<string> cities = await _repository.GetCitiesAsync();

            Assert.Equal(new[] { "Plovdiv", "Sofia", "Varna" }, cities);
        }

        [Fact]
        public async Task Find_WithProperties()
        {
            Agent agent = _context.AddAgent("Georgi", "Dimitrov", "+359888123456", "georgi.dimitrov@gmail.com");
            Location location = _context.AddLocation("Plovdiv", "Kapana", "4000");
            Property property = _context.AddProperty(agent, location, "Renovated flat in Kapana");
            _context.AddImage(property);
            _context.ChangeTracker.Clear();

            Location? found = await _repository.FindAsync(location.Id);
            Location? withProperties = await _repository.FindWithPropertiesAsync(location.Id);

            Assert.Equal(location.Id, found!.Id);
            Assert.Single(withProperties!.Properties);
            Assert.Single(withProperties.Properties.First().Images);
        }

        [Fact]
        public async Task Find_UnknownId_ReturnsNull()
        {
            Assert.Null(await _repository.FindAsync(999));
            Assert.Null(await _repository.FindWithPropertiesAsync(999));
        }

        [Fact]
        public async Task Exists_ByIdAndByCity()
        {
            Location location = _context.AddLocation("Plovdiv", "Kapana", "4000");

            Assert.True(await _repository.ExistsAsync(location.Id));
            Assert.False(await _repository.ExistsAsync(999));
            Assert.True(await _repository.ExistsAsync("Plovdiv", "Kapana", 0));
            Assert.False(await _repository.ExistsAsync("Plovdiv", "Kapana", location.Id));
            Assert.False(await _repository.ExistsAsync("Plovdiv", "Trakia", 0));
        }

        [Fact]
        public async Task GetCityByPostalCode_IgnoresSelf()
        {
            Location location = _context.AddLocation("Burgas", "Sarafovo", "8000");

            Assert.Equal("Burgas", await _repository.GetCityByPostalCodeAsync("8000", 0));
            Assert.Null(await _repository.GetCityByPostalCodeAsync("8000", location.Id));
            Assert.Null(await _repository.GetCityByPostalCodeAsync("6000", 0));
        }
    }
}
