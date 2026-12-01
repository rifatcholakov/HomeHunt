using System.Diagnostics;
using HomeHunt.Controllers;
using HomeHunt.Models;
using HomeHunt.Service.Data.Favorites;
using HomeHunt.Service.Data.Locations;
using HomeHunt.Service.Data.Locations.Response;
using HomeHunt.Service.Data.Properties;
using HomeHunt.Service.Data.Properties.Response;
using HomeHunt.Tests.TestSupport;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace HomeHunt.Tests.Web.Controllers
{
    public class HomeControllerTests
    {
        private static HomeController CreateIndexController()
        {
            Mock<IPropertyService> properties = new Mock<IPropertyService>();
            Mock<ILocationService> locations = new Mock<ILocationService>();
            properties.Setup(p => p.GetRecentPropertiesAsync(3, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<GetPropertiesResponseData>
                {
                    new GetPropertiesResponseData { Id = 1, Title = "Two-bedroom apartment in Lozenets" }
                });
            properties.Setup(p => p.CountAvailablePropertiesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(37);
            properties.Setup(p => p.CountAvailablePropertiesForSaleAsync(It.IsAny<CancellationToken>())).ReturnsAsync(22);
            properties.Setup(p => p.CountAvailablePropertiesForRentAsync(It.IsAny<CancellationToken>())).ReturnsAsync(15);
            locations.Setup(l => l.GetCitiesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<string> { "Plovdiv", "Sofia", "Varna" });
            locations.Setup(l => l.GetCityCountsAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<GetCityCountsResponseData>
                {
                    new GetCityCountsResponseData { City = "Sofia", PropertyCount = 8 }
                });

            return new HomeController(properties.Object, locations.Object, WebTestSupport.Mapper).WithContext();
        }

        [Fact]
        public async Task Index_FillsCounts()
        {
            HomeController controller = CreateIndexController();

            ViewResult result = Assert.IsType<ViewResult>(await controller.Index());

            HomeViewModel model = Assert.IsType<HomeViewModel>(result.Model);
            Assert.Equal(37, model.AvailableCount);
            Assert.Equal(22, model.ForSaleCount);
            Assert.Equal(15, model.ForRentCount);
        }

        [Fact]
        public async Task Index_FillsListsFromServices()
        {
            HomeController controller = CreateIndexController();

            ViewResult result = Assert.IsType<ViewResult>(await controller.Index());

            HomeViewModel model = Assert.IsType<HomeViewModel>(result.Model);
            Assert.Equal("Two-bedroom apartment in Lozenets", Assert.Single(model.RecentProperties).Title);
            Assert.Equal(new[] { "Plovdiv", "Sofia", "Varna" }, model.Cities);
            Assert.Equal(8, Assert.Single(model.CityCounts).PropertyCount);
        }

        [Fact]
        public void About_ReturnsView()
        {
            HomeController controller = new HomeController(Mock.Of<IPropertyService>(), Mock.Of<ILocationService>(), WebTestSupport.Mapper).WithContext();

            Assert.IsType<ViewResult>(controller.About());
        }
    }

    public class ErrorControllerTests
    {
        private static ErrorController Create()
        {
            return new ErrorController().WithContext();
        }

        [Fact]
        public void ServerError_Returns500()
        {
            ViewResult result = Assert.IsType<ViewResult>(Create().ServerError());

            Assert.Equal("ServerError", result.ViewName);
            Assert.Equal(500, Assert.IsType<ErrorViewModel>(result.Model).StatusCode);
        }

        [Fact]
        public void Status_404_NotFound()
        {
            ErrorController controller = Create();

            ViewResult result = Assert.IsType<ViewResult>(controller.Status(404));

            Assert.Equal("NotFound", result.ViewName);
            Assert.Equal(404, controller.Response.StatusCode);
        }

        [Fact]
        public void Status_OtherCode_ServerError()
        {
            ErrorController controller = Create();

            ViewResult result = Assert.IsType<ViewResult>(controller.Status(403));

            Assert.Equal("ServerError", result.ViewName);
            Assert.Equal(403, Assert.IsType<ErrorViewModel>(result.Model).StatusCode);
            Assert.Equal(403, controller.Response.StatusCode);
        }

        [Fact]
        public void RequestId_NoActivity()
        {
            Activity.Current = null;
            ErrorController controller = Create();
            controller.HttpContext.TraceIdentifier = "0HN2KQ8M5T3VD:00000004";

            ErrorViewModel model = Assert.IsType<ErrorViewModel>(Assert.IsType<ViewResult>(controller.ServerError()).Model);

            Assert.Equal("0HN2KQ8M5T3VD:00000004", model.RequestId);
            Assert.True(model.ShowRequestId);
        }

        [Fact]
        public void RequestId_WithActivity()
        {
            using Activity activity = new Activity("HomeHunt.Request").Start();
            ErrorController controller = Create();

            ErrorViewModel model = Assert.IsType<ErrorViewModel>(Assert.IsType<ViewResult>(controller.ServerError()).Model);

            Assert.Equal(activity.Id, model.RequestId);
        }
    }

    public class FavoritesControllerTests
    {
        private const string UserId = "3f2b8a64-5c1d-4e7a-9b0f-1a6d2c8e4f37";

        private readonly Mock<IFavoriteService> _favorites = new Mock<IFavoriteService>();

        private FavoritesController Create()
        {
            return new FavoritesController(_favorites.Object, WebTestSupport.Mapper).WithContext(WebTestSupport.User(UserId));
        }

        [Fact]
        public async Task Index_ShowsFavorites()
        {
            _favorites.Setup(f => f.GetFavoritePropertiesAsync(UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<GetPropertiesResponseData> { new GetPropertiesResponseData { Id = 21, Title = "House with garden near Vitosha" } });

            ViewResult result = Assert.IsType<ViewResult>(await Create().Index());

            Assert.Equal("House with garden near Vitosha", Assert.Single(Assert.IsType<List<PropertyListViewModel>>(result.Model)).Title);
        }

        [Fact]
        public async Task Add_UnknownProperty_IsNotFound()
        {
            _favorites.Setup(f => f.AddFavoriteAsync(UserId, 12, It.IsAny<CancellationToken>())).ReturnsAsync(false);

            Assert.IsType<NotFoundResult>(await Create().Add(12, "/Properties"));
        }

        [Fact]
        public async Task Add_LocalReturnUrl()
        {
            _favorites.Setup(f => f.AddFavoriteAsync(UserId, 12, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            LocalRedirectResult result = Assert.IsType<LocalRedirectResult>(await Create().Add(12, "/Properties?page=2"));

            Assert.Equal("/Properties?page=2", result.Url);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("https://evil.example/steal")]
        [InlineData("//evil.example")]
        public async Task Add_BadReturnUrl(string? returnUrl)
        {
            _favorites.Setup(f => f.AddFavoriteAsync(UserId, 12, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            RedirectToActionResult result = Assert.IsType<RedirectToActionResult>(await Create().Add(12, returnUrl));

            Assert.Equal(nameof(FavoritesController.Index), result.ActionName);
        }

        [Fact]
        public async Task Add_Ajax_NoContent()
        {
            _favorites.Setup(f => f.AddFavoriteAsync(UserId, 12, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            FavoritesController controller = Create();
            controller.Request.Headers.XRequestedWith = "XMLHttpRequest";

            Assert.IsType<NoContentResult>(await controller.Add(12, "/Properties"));
        }

        [Fact]
        public async Task Remove_RedirectsBack()
        {
            LocalRedirectResult result = Assert.IsType<LocalRedirectResult>(await Create().Remove(12, "/Favorites"));

            Assert.Equal("/Favorites", result.Url);
            _favorites.Verify(f => f.RemoveFavoriteAsync(UserId, 12, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Remove_Ajax_NoContent()
        {
            FavoritesController controller = Create();
            controller.Request.Headers.XRequestedWith = "XMLHttpRequest";

            Assert.IsType<NoContentResult>(await controller.Remove(12, null));
        }
    }
}
