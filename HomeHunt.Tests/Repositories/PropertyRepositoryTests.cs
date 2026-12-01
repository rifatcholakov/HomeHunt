using HomeHunt.Common;
using HomeHunt.Common.Enums;
using HomeHunt.Data;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data.Properties.Response;
using HomeHunt.Tests.TestSupport;

namespace HomeHunt.Tests.Repositories
{
    public class PropertyRepositoryTests
    {
        private readonly ApplicationDbContext _context = TestDb.Create();
        private readonly PropertyRepository _repository;
        private readonly Agent _agent;
        private readonly Location _sofia;
        private readonly Location _varna;

        public PropertyRepositoryTests()
        {
            _repository = new PropertyRepository(_context, TestMapper.Configuration);
            _agent = _context.AddAgent("Georgi", "Dimitrov", "+359888123456", "georgi.dimitrov@gmail.com", "Imoti Plus");
            _sofia = _context.AddLocation("Sofia", "Center", "1000");
            _varna = _context.AddLocation("Varna", "Sea Garden", "9000");
        }

        private PropertySearchCriteria Criteria(Action<PropertySearchCriteria>? change = null)
        {
            PropertySearchCriteria criteria = new PropertySearchCriteria { PageSize = 50 };
            change?.Invoke(criteria);
            return criteria;
        }

        [Fact]
        public async Task Search_NoFilters()
        {
            _context.AddProperty(_agent, _sofia, "Studio in Studentski grad", createdOn: new DateTime(2024, 3, 12));
            _context.AddProperty(_agent, _sofia, "Two-bedroom apartment in Lozenets", createdOn: new DateTime(2026, 1, 20));

            PagedResponseData<GetPropertiesResponseData> result = await _repository.SearchAsync<GetPropertiesResponseData>(Criteria());

            Assert.Equal(2, result.TotalCount);
            Assert.Equal(new[] { "Two-bedroom apartment in Lozenets", "Studio in Studentski grad" }, result.Items.Select(p => p.Title));
        }

        [Fact]
        public async Task Search_FiltersByCity()
        {
            _context.AddProperty(_agent, _sofia, "Apartment in Lyulin");
            _context.AddProperty(_agent, _varna, "Flat near the Sea Garden");

            var result = await _repository.SearchAsync<GetPropertiesResponseData>(Criteria(c => c.City = "Varna"));

            Assert.Equal("Flat near the Sea Garden", Assert.Single(result.Items).Title);
        }

        [Fact]
        public async Task Search_ByTypeAndListing()
        {
            _context.AddProperty(_agent, _sofia, "House with garden near Vitosha", type: PropertyType.House, listing: ListingType.Sale);
            _context.AddProperty(_agent, _sofia, "House in Bankya for rent", type: PropertyType.House, listing: ListingType.Rent);
            _context.AddProperty(_agent, _sofia, "One-bedroom flat in Mladost for rent", type: PropertyType.Apartment, listing: ListingType.Rent);

            var houses = await _repository.SearchAsync<GetPropertiesResponseData>(Criteria(c => c.PropertyType = PropertyType.House));
            var rents = await _repository.SearchAsync<GetPropertiesResponseData>(Criteria(c => c.ListingType = ListingType.Rent));
            var houseRents = await _repository.SearchAsync<GetPropertiesResponseData>(Criteria(c =>
            {
                c.PropertyType = PropertyType.House;
                c.ListingType = ListingType.Rent;
            }));

            Assert.Equal(2, houses.TotalCount);
            Assert.Equal(2, rents.TotalCount);
            Assert.Equal("House in Bankya for rent", Assert.Single(houseRents.Items).Title);
        }

        [Fact]
        public async Task Search_ByPriceBedsArea()
        {
            _context.AddProperty(_agent, _sofia, "Studio in Studentski grad", price: 68000, bedrooms: 1, area: 32);
            _context.AddProperty(_agent, _sofia, "Three-room apartment in Lozenets", price: 145000, bedrooms: 3, area: 88);
            _context.AddProperty(_agent, _sofia, "Villa in Boyana", price: 420000, bedrooms: 5, area: 260);

            var byPrice = await _repository.SearchAsync<GetPropertiesResponseData>(Criteria(c =>
            {
                c.MinPrice = 100000;
                c.MaxPrice = 200000;
            }));
            var byBedrooms = await _repository.SearchAsync<GetPropertiesResponseData>(Criteria(c => c.MinBedrooms = 3));
            var byArea = await _repository.SearchAsync<GetPropertiesResponseData>(Criteria(c => c.MinArea = 100));

            Assert.Equal("Three-room apartment in Lozenets", Assert.Single(byPrice.Items).Title);
            Assert.Equal(2, byBedrooms.TotalCount);
            Assert.Equal("Villa in Boyana", Assert.Single(byArea.Items).Title);
        }

        [Theory]
        [InlineData(SortOptions.PriceAsc, "Studio in Studentski grad", "Three-room apartment in Lozenets", "House in Bankya")]
        [InlineData(SortOptions.PriceDesc, "House in Bankya", "Three-room apartment in Lozenets", "Studio in Studentski grad")]
        [InlineData(SortOptions.Area, "Three-room apartment in Lozenets", "House in Bankya", "Studio in Studentski grad")]
        [InlineData(SortOptions.Newest, "House in Bankya", "Three-room apartment in Lozenets", "Studio in Studentski grad")]
        [InlineData("unknown", "House in Bankya", "Three-room apartment in Lozenets", "Studio in Studentski grad")]
        public async Task Search_Sorts(string sortBy, string first, string second, string third)
        {
            _context.AddProperty(_agent, _sofia, "Studio in Studentski grad", price: 65000, area: 28, createdOn: new DateTime(2024, 4, 3));
            _context.AddProperty(_agent, _sofia, "Three-room apartment in Lozenets", price: 98000, area: 84, createdOn: new DateTime(2025, 9, 17));
            _context.AddProperty(_agent, _sofia, "House in Bankya", price: 145000, area: 52, createdOn: new DateTime(2026, 2, 1));

            var result = await _repository.SearchAsync<GetPropertiesResponseData>(Criteria(c => c.SortBy = sortBy));

            Assert.Equal(new[] { first, second, third }, result.Items.Select(p => p.Title));
        }

        [Fact]
        public async Task Search_Pages()
        {
            string[] titles =
            {
                "Studio in Mladost",
                "One-bedroom flat in Lyulin",
                "Two-bedroom apartment in Lozenets",
                "House in Bankya",
                "Villa in Boyana"
            };
            decimal[] prices = { 52000, 69000, 135000, 210000, 380000 };

            for (int i = 0; i < titles.Length; i++)
            {
                _context.AddProperty(_agent, _sofia, titles[i], price: prices[i]);
            }

            var second = await _repository.SearchAsync<GetPropertiesResponseData>(Criteria(c =>
            {
                c.SortBy = SortOptions.PriceAsc;
                c.PageSize = 2;
                c.Page = 2;
            }));
            var tooFar = await _repository.SearchAsync<GetPropertiesResponseData>(Criteria(c =>
            {
                c.PageSize = 2;
                c.Page = 99;
            }));

            Assert.Equal(new[] { "Two-bedroom apartment in Lozenets", "House in Bankya" }, second.Items.Select(p => p.Title));
            Assert.Equal(3, second.TotalPages);
            Assert.Equal(5, second.TotalCount);
            Assert.Equal(3, tooFar.Page);
        }

        [Fact]
        public async Task Search_MapsFields()
        {
            Property property = _context.AddProperty(_agent, _sofia, "Two-bedroom apartment in Lozenets");
            _context.AddImage(property, url: "https://res.cloudinary.com/homehunt/image/upload/lozenets-kitchen.jpg", sortOrder: 1);
            _context.AddImage(property, url: "https://res.cloudinary.com/homehunt/image/upload/lozenets-living-room.jpg", sortOrder: 0);

            var result = await _repository.SearchAsync<GetPropertiesResponseData>(Criteria());

            GetPropertiesResponseData item = Assert.Single(result.Items);
            Assert.Equal("Sofia", item.City);
            Assert.Equal("Center", item.Neighborhood);
            Assert.Equal(_agent.UserId, item.OwnerUserId);
            Assert.Equal("https://res.cloudinary.com/homehunt/image/upload/lozenets-living-room.jpg", item.ImageUrl);
        }

        [Fact]
        public async Task GetRecent_Limited()
        {
            _context.AddProperty(_agent, _sofia, "Studio in Studentski grad", createdOn: new DateTime(2024, 5, 6));
            _context.AddProperty(_agent, _sofia, "One-bedroom flat in Mladost", createdOn: new DateTime(2025, 8, 30));
            _context.AddProperty(_agent, _sofia, "House with garden near Vitosha", createdOn: new DateTime(2026, 1, 14));

            List<GetPropertiesResponseData> result = await _repository.GetRecentAsync<GetPropertiesResponseData>(2);

            Assert.Equal(new[] { "House with garden near Vitosha", "One-bedroom flat in Mladost" }, result.Select(p => p.Title));
        }

        [Fact]
        public async Task Get_WithAgentAndImages()
        {
            Property property = _context.AddProperty(_agent, _sofia, "Three-room apartment in Lozenets");
            _context.AddImage(property, url: "https://res.cloudinary.com/homehunt/image/upload/bedroom.jpg", sortOrder: 2);
            _context.AddImage(property, url: "https://res.cloudinary.com/homehunt/image/upload/living-room.jpg", sortOrder: 1);

            GetPropertyDetailsResponseData? details = await _repository.GetAsync<GetPropertyDetailsResponseData>(property.Id);

            Assert.NotNull(details);
            Assert.Equal("Three-room apartment in Lozenets", details.Title);
            Assert.Equal("georgi.dimitrov@gmail.com", details.AgentEmail);
            Assert.Equal(
                new[]
                {
                    "https://res.cloudinary.com/homehunt/image/upload/living-room.jpg",
                    "https://res.cloudinary.com/homehunt/image/upload/bedroom.jpg"
                },
                details.Images.Select(i => i.Url));
        }

        [Fact]
        public async Task Get_UnknownId_Null()
        {
            Assert.Null(await _repository.GetAsync<GetPropertyDetailsResponseData>(999));
        }

        [Fact]
        public async Task FindWithImages_LoadsImages()
        {
            Property property = _context.AddProperty(_agent, _sofia, "Maisonette in Studentski grad");
            _context.AddImage(property);
            _context.ChangeTracker.Clear();

            Property? found = await _repository.FindWithImagesAsync(property.Id);

            Assert.NotNull(found);
            Assert.Single(found.Images);
        }

        [Fact]
        public async Task FindWithImages_UnknownId_ReturnsNull()
        {
            Assert.Null(await _repository.FindWithImagesAsync(999));
        }

        [Fact]
        public async Task GetOwnerUserId_OrNull()
        {
            Property property = _context.AddProperty(_agent, _sofia, "Office in Sofia center");

            Assert.Equal(_agent.UserId, await _repository.GetOwnerUserIdAsync(property.Id));
            Assert.Null(await _repository.GetOwnerUserIdAsync(999));
        }

        [Fact]
        public async Task Exists_AgentHasProperties()
        {
            Property property = _context.AddProperty(_agent, _sofia, "Garage in Mladost");
            Agent other = _context.AddAgent("Maria", "Ivanova", "+359877654321", "maria.g@abv.bg");

            Assert.True(await _repository.ExistsAsync(property.Id));
            Assert.False(await _repository.ExistsAsync(999));
            Assert.True(await _repository.AgentHasPropertiesAsync(_agent.Id));
            Assert.False(await _repository.AgentHasPropertiesAsync(other.Id));
        }

        [Fact]
        public async Task Count_WithFilters()
        {
            _context.AddProperty(_agent, _sofia, "Studio in Studentski grad", status: PropertyStatus.Available, listing: ListingType.Sale);
            _context.AddProperty(_agent, _sofia, "One-bedroom flat in Mladost", status: PropertyStatus.Available, listing: ListingType.Rent);
            _context.AddProperty(_agent, _sofia, "House in Bankya", status: PropertyStatus.Sold, listing: ListingType.Sale);

            Assert.Equal(3, await _repository.CountAsync());
            Assert.Equal(3, await _repository.CountAsync(null, null));
            Assert.Equal(2, await _repository.CountAsync(PropertyStatus.Available, null));
            Assert.Equal(2, await _repository.CountAsync(null, ListingType.Sale));
            Assert.Equal(1, await _repository.CountAsync(PropertyStatus.Available, ListingType.Sale));
        }

        [Fact]
        public async Task GetStatusCounts_GroupsByStatus()
        {
            _context.AddProperty(_agent, _sofia, "Studio in Studentski grad", status: PropertyStatus.Available);
            _context.AddProperty(_agent, _sofia, "Two-bedroom apartment in Lozenets", status: PropertyStatus.Available);
            _context.AddProperty(_agent, _sofia, "House in Bankya", status: PropertyStatus.Sold);

            List<PropertyStatusCount> counts = await _repository.GetStatusCountsAsync();

            Assert.Equal(2, counts.Single(c => c.Status == PropertyStatus.Available).Count);
            Assert.Equal(1, counts.Single(c => c.Status == PropertyStatus.Sold).Count);
        }

        [Fact]
        public async Task GetCityCounts_Ordered()
        {
            _context.AddProperty(_agent, _varna, "Flat near the Sea Garden");
            _context.AddProperty(_agent, _sofia, "Studio in Mladost");
            _context.AddProperty(_agent, _sofia, "Apartment in Lyulin");

            List<CityPropertyCount> counts = await _repository.GetCityCountsAsync();

            Assert.Equal(new[] { "Sofia", "Varna" }, counts.Select(c => c.City));
            Assert.Equal(new[] { 2, 1 }, counts.Select(c => c.PropertyCount));
        }

        [Fact]
        public async Task AddAndRemove_AfterSave()
        {
            Property property = new Property
            {
                Title = "Apartment in Mladost",
                Description = "Bright apartment close to the metro with a south facing balcony",
                AgentId = _agent.Id,
                LocationId = _sofia.Id
            };

            _repository.Add(property);
            await _context.SaveChangesAsync();
            Assert.Equal(1, await _repository.CountAsync());

            _repository.Remove(new[] { property });
            await _context.SaveChangesAsync();
            Assert.Equal(0, await _repository.CountAsync());

            _repository.Add(property);
            await _context.SaveChangesAsync();
            _repository.Remove(property);
            await _context.SaveChangesAsync();
            Assert.Equal(0, await _repository.CountAsync());
        }
    }
}
