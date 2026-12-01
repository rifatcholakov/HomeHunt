using HomeHunt.Common.Enums;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data.Dashboard.Response;
using HomeHunt.Service.Data.Properties.Response;
using HomeHunt.Services;
using HomeHunt.Tests.TestSupport;
using Moq;

namespace HomeHunt.Tests.Services
{
    public class FavoriteServiceTests
    {
        private const string UserId = "a8d41f3e-62b7-4c19-b5e0-9f7a3c2d1e84";

        private readonly Mock<IFavoriteRepository> _favorites = new Mock<IFavoriteRepository>();
        private readonly Mock<IPropertyRepository> _properties = new Mock<IPropertyRepository>();
        private readonly Mock<IUnitOfWork> _unitOfWork = new Mock<IUnitOfWork>();
        private readonly FavoriteService _service;

        public FavoriteServiceTests()
        {
            _service = new FavoriteService(_favorites.Object, _properties.Object, _unitOfWork.Object);
        }

        [Fact]
        public async Task Add_UnknownPropertyReturnsFalse()
        {
            Assert.False(await _service.AddFavoriteAsync(UserId, 27));
            _favorites.Verify(f => f.Add(It.IsAny<FavoriteProperty>()), Times.Never);
        }

        [Fact]
        public async Task Add_AlreadyFavoriteDoesNothing()
        {
            _properties.Setup(p => p.ExistsAsync(27, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            _favorites.Setup(f => f.ExistsAsync(UserId, 27, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            Assert.True(await _service.AddFavoriteAsync(UserId, 27));
            _favorites.Verify(f => f.Add(It.IsAny<FavoriteProperty>()), Times.Never);
        }

        [Fact]
        public async Task Add_SavesFavorite()
        {
            _properties.Setup(p => p.ExistsAsync(27, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            FavoriteProperty? added = null;
            _favorites.Setup(f => f.Add(It.IsAny<FavoriteProperty>())).Callback<FavoriteProperty>(f => added = f);

            Assert.True(await _service.AddFavoriteAsync(UserId, 27));

            Assert.Equal(UserId, added!.UserId);
            Assert.Equal(27, added.PropertyId);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Add_DuplicateKeyIsSuccess()
        {
            _properties.Setup(p => p.ExistsAsync(27, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new DataUpdateException("Duplicate key in Favorites", new Exception("PK_FavoriteProperties")) { IsDuplicate = true });

            Assert.True(await _service.AddFavoriteAsync(UserId, 27));
        }

        [Fact]
        public async Task Add_OtherFailuresThrow()
        {
            _properties.Setup(p => p.ExistsAsync(27, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new DataUpdateException("Database is unavailable", new Exception("Timeout expired")));

            await Assert.ThrowsAsync<DataUpdateException>(() => _service.AddFavoriteAsync(UserId, 27));
        }

        [Fact]
        public async Task Remove_DeletesFavorite()
        {
            FavoriteProperty favorite = new FavoriteProperty { UserId = UserId, PropertyId = 27 };
            _favorites.Setup(f => f.FindAsync(UserId, 27, It.IsAny<CancellationToken>())).ReturnsAsync(favorite);

            await _service.RemoveFavoriteAsync(UserId, 27);
            await _service.RemoveFavoriteAsync(UserId, 28);

            _favorites.Verify(f => f.Remove(favorite), Times.Once);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetFavoritePropertyIds_ReturnsSet()
        {
            _favorites.Setup(f => f.GetPropertyIdsAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<int> { 14, 27, 27 });

            HashSet<int> ids = await _service.GetFavoritePropertyIdsAsync(UserId);

            Assert.Equal(new HashSet<int> { 14, 27 }, ids);
        }

        [Fact]
        public async Task GetFavoriteProperties_ReturnsList()
        {
            List<GetPropertiesResponseData> properties = new List<GetPropertiesResponseData>
            {
                new GetPropertiesResponseData { Id = 31 }
            };
            _favorites.Setup(f => f.GetPropertiesAsync<GetPropertiesResponseData>(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(properties);

            Assert.Same(properties, await _service.GetFavoritePropertiesAsync(UserId));
        }
    }

    public class DashboardServiceTests
    {
        private readonly Mock<IPropertyRepository> _properties = new Mock<IPropertyRepository>();
        private readonly Mock<IAgentRepository> _agents = new Mock<IAgentRepository>();
        private readonly Mock<ILocationRepository> _locations = new Mock<ILocationRepository>();
        private readonly Mock<IUserRepository> _users = new Mock<IUserRepository>();
        private readonly Mock<IFavoriteRepository> _favorites = new Mock<IFavoriteRepository>();
        private readonly DashboardService _service;

        public DashboardServiceTests()
        {
            _properties.Setup(p => p.GetStatusCountsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new List<PropertyStatusCount>());
            _properties.Setup(p => p.GetRecentAsync<GetDashboardPropertyResponseData>(5, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<GetDashboardPropertyResponseData>());
            _agents.Setup(a => a.GetTopAsync<GetDashboardAgentResponseData>(5, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<GetDashboardAgentResponseData>());

            _service = new DashboardService(_properties.Object, _agents.Object, _locations.Object, _users.Object, _favorites.Object, TestMapper.Mapper);
        }

        [Fact]
        public async Task GetDashboard_FillsCounts()
        {
            _properties.Setup(p => p.CountAsync(It.IsAny<CancellationToken>())).ReturnsAsync(48);
            _properties.Setup(p => p.CountAsync(PropertyStatus.Available, null, It.IsAny<CancellationToken>())).ReturnsAsync(31);
            _properties.Setup(p => p.CountAsync(null, ListingType.Sale, It.IsAny<CancellationToken>())).ReturnsAsync(29);
            _properties.Setup(p => p.CountAsync(null, ListingType.Rent, It.IsAny<CancellationToken>())).ReturnsAsync(19);
            _properties.Setup(p => p.GetStatusCountsAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<PropertyStatusCount> { new PropertyStatusCount { Status = PropertyStatus.Sold, Count = 5 } });
            _agents.Setup(a => a.CountAsync(It.IsAny<CancellationToken>())).ReturnsAsync(6);
            _locations.Setup(l => l.CountAsync(It.IsAny<CancellationToken>())).ReturnsAsync(9);
            _users.Setup(u => u.CountAsync(It.IsAny<CancellationToken>())).ReturnsAsync(112);
            _favorites.Setup(f => f.CountAsync(It.IsAny<CancellationToken>())).ReturnsAsync(57);

            GetDashboardResponseData dashboard = await _service.GetDashboardAsync();

            Assert.Equal(48, dashboard.PropertyCount);
            Assert.Equal(31, dashboard.AvailablePropertyCount);
            Assert.Equal(6, dashboard.AgentCount);
            Assert.Equal(9, dashboard.LocationCount);
            Assert.Equal(112, dashboard.UserCount);
            Assert.Equal(57, dashboard.FavoriteCount);
            Assert.Equal(29, dashboard.ForSaleCount);
            Assert.Equal(19, dashboard.ForRentCount);
            GetStatusCountResponseData status = Assert.Single(dashboard.StatusCounts);
            Assert.Equal(PropertyStatus.Sold, status.Status);
            Assert.Equal(5, status.Count);
        }

        [Fact]
        public async Task GetDashboard_FillsLists()
        {
            _properties.Setup(p => p.GetRecentAsync<GetDashboardPropertyResponseData>(5, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<GetDashboardPropertyResponseData> { new GetDashboardPropertyResponseData { Title = "Two-bedroom apartment in Lozenets" } });
            _agents.Setup(a => a.GetTopAsync<GetDashboardAgentResponseData>(5, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<GetDashboardAgentResponseData> { new GetDashboardAgentResponseData { FirstName = "Elena" } });

            GetDashboardResponseData dashboard = await _service.GetDashboardAsync();

            Assert.Equal("Two-bedroom apartment in Lozenets", Assert.Single(dashboard.RecentProperties).Title);
            Assert.Equal("Elena", Assert.Single(dashboard.TopAgents).FirstName);
        }
    }
}
