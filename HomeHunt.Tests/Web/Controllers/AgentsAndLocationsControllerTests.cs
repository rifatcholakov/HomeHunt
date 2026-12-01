using HomeHunt.Common;
using HomeHunt.Controllers;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Agents;
using HomeHunt.Service.Data.Agents.Request;
using HomeHunt.Service.Data.Agents.Response;
using HomeHunt.Service.Data.Locations;
using HomeHunt.Service.Data.Locations.Request;
using HomeHunt.Service.Data.Locations.Response;
using HomeHunt.Tests.TestSupport;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace HomeHunt.Tests.Web.Controllers
{
    public class AgentsControllerTests
    {
        private const string AdminUserId = "c0a8f7d2-3e15-4b6a-9d84-2f7b1e6a5c30";
        private const string MariaPhone = "+359887456123";
        private const string MariaEmail = "maria.g@abv.bg";
        private const int AgentId = 8;

        private readonly Mock<IAgentService> _agents = new Mock<IAgentService>();

        private AgentsController Create()
        {
            return new AgentsController(_agents.Object, WebTestSupport.Mapper)
                .WithContext(WebTestSupport.User(AdminUserId, "admin@homehunt.bg", Roles.Administrator));
        }

        private static AgentFormViewModel ValidForm(int id = AgentId)
        {
            return new AgentFormViewModel
            {
                Id = id,
                FirstName = "Maria",
                LastName = "Georgieva",
                Email = MariaEmail,
                Phone = MariaPhone
            };
        }

        private static AgentCreateViewModel ValidCreateForm()
        {
            return new AgentCreateViewModel
            {
                FirstName = "Maria",
                LastName = "Georgieva",
                Email = MariaEmail,
                Phone = MariaPhone,
                Password = "Parola123!"
            };
        }

        [Fact]
        public async Task Index_ReturnsPagedAgents()
        {
            _agents.Setup(a => a.GetAllAgentsAsync(2, DisplayConstants.TablePageSize, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResponseData<GetAllAgentsResponseData>
                {
                    Items = new List<GetAllAgentsResponseData>
                    {
                        new GetAllAgentsResponseData { Id = AgentId, FirstName = "Georgi" }
                    },
                    Page = 2,
                    TotalPages = 3
                });

            ViewResult result = Assert.IsType<ViewResult>(await Create().Index(2));

            PagedViewModel<AgentListViewModel> model = Assert.IsType<PagedViewModel<AgentListViewModel>>(result.Model);
            Assert.Equal("Georgi", Assert.Single(model.Items).FirstName);
            Assert.Equal(2, model.Pagination.CurrentPage);
            Assert.Equal(3, model.Pagination.TotalPages);
        }

        [Fact]
        public async Task Details_Unknown_NotFound()
        {
            Assert.IsType<NotFoundResult>(await Create().Details(AgentId));
        }

        [Fact]
        public async Task Details_Known_ReturnsView()
        {
            _agents.Setup(a => a.GetAgentDetailsAsync(AgentId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetAgentDetailsResponseData { Id = AgentId, FirstName = "Maria", PropertyCount = 6 });

            ViewResult result = Assert.IsType<ViewResult>(await Create().Details(AgentId));

            Assert.Equal(6, Assert.IsType<AgentDetailsViewModel>(result.Model).PropertyCount);
        }

        [Fact]
        public async Task EditGet_Unknown_NotFound()
        {
            Assert.IsType<NotFoundResult>(await Create().Edit(AgentId));
        }

        [Fact]
        public async Task EditGet_Known_ReturnsForm()
        {
            _agents.Setup(a => a.GetAgentForEditAsync(AgentId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetAgentForEditResponseData { Id = AgentId, FirstName = "Maria", Phone = MariaPhone });

            ViewResult result = Assert.IsType<ViewResult>(await Create().Edit(AgentId));

            Assert.Equal("Maria", Assert.IsType<AgentFormViewModel>(result.Model).FirstName);
        }

        [Fact]
        public async Task EditPost_IdMismatch_NotFound()
        {
            Assert.IsType<NotFoundResult>(await Create().Edit(AgentId, ValidForm(id: 9)));
        }

        [Fact]
        public async Task EditPost_InvalidModel_ReturnsForm()
        {
            AgentsController controller = Create();
            controller.ModelState.AddModelError("FirstName", "The First name field is required.");

            Assert.IsType<ViewResult>(await controller.Edit(AgentId, ValidForm()));

            _agents.Verify(a => a.UpdateAgentAsync(It.IsAny<int>(), It.IsAny<AgentProfileRequestData>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task EditPost_PhoneTaken_Rejected()
        {
            AgentsController controller = Create();
            _agents.Setup(a => a.PhoneExistsAsync(MariaPhone, AgentId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            Assert.IsType<ViewResult>(await controller.Edit(AgentId, ValidForm()));

            Assert.Equal(Messages.Agent.PhoneTakenMessage, controller.ModelState[nameof(AgentFormViewModel.Phone)]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task EditPost_ServiceNotFound_NotFound()
        {
            _agents.Setup(a => a.UpdateAgentAsync(AgentId, It.IsAny<AgentProfileRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { NotFound = true });

            Assert.IsType<NotFoundResult>(await Create().Edit(AgentId, ValidForm()));
        }

        [Fact]
        public async Task EditPost_ServiceFailure_PhoneError()
        {
            AgentsController controller = Create();
            _agents.Setup(a => a.UpdateAgentAsync(AgentId, It.IsAny<AgentProfileRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Errors = new List<string> { "This phone number is already in use." } });

            Assert.IsType<ViewResult>(await controller.Edit(AgentId, ValidForm()));

            Assert.Equal(
                "This phone number is already in use.",
                controller.ModelState[nameof(AgentFormViewModel.Phone)]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task EditPost_Success_RedirectsDetails()
        {
            AgentsController controller = Create();
            _agents.Setup(a => a.UpdateAgentAsync(AgentId, It.IsAny<AgentProfileRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            RedirectToActionResult result = Assert.IsType<RedirectToActionResult>(await controller.Edit(AgentId, ValidForm()));

            Assert.Equal(nameof(AgentsController.Details), result.ActionName);
            Assert.Equal(AgentId, result.RouteValues!["id"]);
            Assert.Equal(Messages.Agent.UpdatedMessage, controller.TempData[TempDataKeys.SuccessMessage]);
        }

        [Fact]
        public async Task DeleteGet_Unknown_NotFound()
        {
            Assert.IsType<NotFoundResult>(await Create().Delete(AgentId));
        }

        [Fact]
        public async Task DeleteGet_Known_ShowsConfirm()
        {
            _agents.Setup(a => a.GetAgentDetailsAsync(AgentId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetAgentDetailsResponseData { Id = AgentId });

            Assert.IsType<AgentDetailsViewModel>(Assert.IsType<ViewResult>(await Create().Delete(AgentId)).Model);
        }

        [Fact]
        public async Task DeleteConfirmed_NothingDeleted_NotFound()
        {
            Assert.IsType<NotFoundResult>(await Create().DeleteConfirmed(AgentId));
        }

        [Fact]
        public async Task DeleteConfirmed_Deleted_Redirects()
        {
            AgentsController controller = Create();
            _agents.Setup(a => a.DeleteAgentAsync(AgentId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            RedirectToActionResult result = Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(AgentId));

            Assert.Equal(nameof(AgentsController.Index), result.ActionName);
            Assert.Equal(Messages.Agent.DeletedMessage, controller.TempData[TempDataKeys.SuccessMessage]);
        }

        [Fact]
        public void CreateGet_ReturnsEmptyForm()
        {
            Assert.IsType<AgentCreateViewModel>(Assert.IsType<ViewResult>(Create().Create()).Model);
        }

        [Fact]
        public async Task CreatePost_InvalidModel_ReturnsForm()
        {
            AgentsController controller = Create();
            controller.ModelState.AddModelError("Email", "The Email field is required.");

            Assert.IsType<ViewResult>(await controller.Create(ValidCreateForm()));

            _agents.Verify(a => a.CreateAgentAsync(It.IsAny<CreateAgentRequestData>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreatePost_EmailTaken_Rejected()
        {
            AgentsController controller = Create();
            _agents.Setup(a => a.EmailExistsAsync(MariaEmail, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            _agents.Setup(a => a.PhoneExistsAsync(MariaPhone, 0, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            Assert.IsType<ViewResult>(await controller.Create(ValidCreateForm()));

            Assert.Equal(Messages.Agent.EmailExistsMessage, controller.ModelState[nameof(AgentCreateViewModel.Email)]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task CreatePost_PhoneTaken_Rejected()
        {
            AgentsController controller = Create();
            _agents.Setup(a => a.EmailExistsAsync(MariaEmail, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            _agents.Setup(a => a.PhoneExistsAsync(MariaPhone, 0, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            Assert.IsType<ViewResult>(await controller.Create(ValidCreateForm()));

            Assert.Equal(Messages.Agent.PhoneTakenMessage, controller.ModelState[nameof(AgentCreateViewModel.Phone)]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task CreatePost_ServiceFailure_ShowsErrors()
        {
            AgentsController controller = Create();
            _agents.Setup(a => a.CreateAgentAsync(It.IsAny<CreateAgentRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Errors = new List<string> { "Password too weak" } });

            Assert.IsType<ViewResult>(await controller.Create(ValidCreateForm()));

            Assert.Equal("Password too weak", controller.ModelState[string.Empty]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task CreatePost_Success_Redirects()
        {
            AgentsController controller = Create();
            _agents.Setup(a => a.CreateAgentAsync(It.IsAny<CreateAgentRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            RedirectToActionResult result = Assert.IsType<RedirectToActionResult>(await controller.Create(ValidCreateForm()));

            Assert.Equal(nameof(AgentsController.Index), result.ActionName);
            Assert.Equal(Messages.Agent.CreatedMessage, controller.TempData[TempDataKeys.SuccessMessage]);
        }

        [Fact]
        public async Task CreatePost_Success_SendsFormData()
        {
            AgentsController controller = Create();
            _agents.Setup(a => a.CreateAgentAsync(It.IsAny<CreateAgentRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            await controller.Create(ValidCreateForm());

            _agents.Verify(a => a.CreateAgentAsync(
                It.Is<CreateAgentRequestData>(r => r.Email == MariaEmail && r.Password == "Parola123!" && r.FirstName == "Maria"),
                It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    public class LocationsControllerTests
    {
        private const string AdminUserId = "c0a8f7d2-3e15-4b6a-9d84-2f7b1e6a5c30";
        private const int LocationId = 6;

        private readonly Mock<ILocationService> _locations = new Mock<ILocationService>();

        private LocationsController Create()
        {
            return new LocationsController(_locations.Object, WebTestSupport.Mapper)
                .WithContext(WebTestSupport.User(AdminUserId, "admin@homehunt.bg", Roles.Administrator));
        }

        private static LocationFormViewModel ValidForm(int id = LocationId)
        {
            return new LocationFormViewModel { Id = id, City = "Varna", Neighborhood = "Sea Garden", PostalCode = "9000" };
        }

        private static LocationFormViewModel SofiaForm(int id = LocationId)
        {
            return new LocationFormViewModel { Id = id, City = "Sofia", Neighborhood = "Lozenets", PostalCode = "1164" };
        }

        [Fact]
        public async Task Index_ReturnsPagedLocations()
        {
            _locations.Setup(l => l.GetAllLocationsAsync(1, DisplayConstants.TablePageSize, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResponseData<GetAllLocationsResponseData>
                {
                    Items = new List<GetAllLocationsResponseData>
                    {
                        new GetAllLocationsResponseData { Id = LocationId, City = "Plovdiv" }
                    },
                    Page = 1,
                    TotalPages = 1
                });

            ViewResult result = Assert.IsType<ViewResult>(await Create().Index());

            Assert.Equal("Plovdiv", Assert.Single(Assert.IsType<PagedViewModel<LocationListViewModel>>(result.Model).Items).City);
        }

        [Fact]
        public async Task Details_Unknown_NotFound()
        {
            Assert.IsType<NotFoundResult>(await Create().Details(LocationId));
        }

        [Fact]
        public async Task Details_Known_ReturnsView()
        {
            _locations.Setup(l => l.GetLocationDetailsAsync(LocationId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetLocationDetailsResponseData { Id = LocationId, City = "Burgas" });

            Assert.Equal("Burgas", Assert.IsType<LocationDetailsViewModel>(Assert.IsType<ViewResult>(await Create().Details(LocationId)).Model).City);
        }

        [Fact]
        public void CreateGet_ReturnsEmptyForm()
        {
            Assert.IsType<LocationFormViewModel>(Assert.IsType<ViewResult>(Create().Create()).Model);
        }

        [Fact]
        public async Task CreatePost_InvalidModel_ReturnsForm()
        {
            LocationsController controller = Create();
            controller.ModelState.AddModelError("City", "The City field is required.");

            Assert.IsType<ViewResult>(await controller.Create(ValidForm()));

            _locations.Verify(l => l.CreateLocationAsync(It.IsAny<SaveLocationRequestData>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreatePost_Duplicate_Rejected()
        {
            LocationsController controller = Create();
            _locations.Setup(l => l.LocationExistsAsync("Sofia", "Lozenets", 0, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            Assert.IsType<ViewResult>(await controller.Create(SofiaForm()));

            Assert.Equal(Messages.Location.AlreadyExistsMessage, controller.ModelState[nameof(LocationFormViewModel.Neighborhood)]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task CreatePost_PostalOtherCity_Rejected()
        {
            LocationsController controller = Create();
            _locations.Setup(l => l.GetCityByPostalCodeAsync("9000", 0, It.IsAny<CancellationToken>())).ReturnsAsync("Burgas");

            Assert.IsType<ViewResult>(await controller.Create(ValidForm()));

            Assert.Equal(
                string.Format(Messages.Location.PostalCodeBelongsToMessage, "Burgas"),
                controller.ModelState[nameof(LocationFormViewModel.PostalCode)]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task CreatePost_PostalSameCityCase_Accepted()
        {
            LocationsController controller = Create();
            _locations.Setup(l => l.GetCityByPostalCodeAsync("9000", 0, It.IsAny<CancellationToken>())).ReturnsAsync("VARNA");
            _locations.Setup(l => l.CreateLocationAsync(It.IsAny<SaveLocationRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            Assert.IsType<RedirectToActionResult>(await controller.Create(ValidForm()));
        }

        [Fact]
        public async Task CreatePost_ServiceFailure_NeighborhoodError()
        {
            LocationsController controller = Create();
            _locations.Setup(l => l.CreateLocationAsync(It.IsAny<SaveLocationRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Errors = new List<string> { "This location is already registered." } });

            Assert.IsType<ViewResult>(await controller.Create(ValidForm()));

            Assert.Equal(
                "This location is already registered.",
                controller.ModelState[nameof(LocationFormViewModel.Neighborhood)]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task CreatePost_Success_Redirects()
        {
            LocationsController controller = Create();
            _locations.Setup(l => l.CreateLocationAsync(It.IsAny<SaveLocationRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            RedirectToActionResult result = Assert.IsType<RedirectToActionResult>(await controller.Create(SofiaForm()));

            Assert.Equal(nameof(LocationsController.Index), result.ActionName);
            Assert.Equal(Messages.Location.CreatedMessage, controller.TempData[TempDataKeys.SuccessMessage]);
        }

        [Fact]
        public async Task CreatePost_Success_SendsFormData()
        {
            LocationsController controller = Create();
            _locations.Setup(l => l.CreateLocationAsync(It.IsAny<SaveLocationRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            await controller.Create(SofiaForm());

            _locations.Verify(l => l.CreateLocationAsync(
                It.Is<SaveLocationRequestData>(r => r.City == "Sofia" && r.PostalCode == "1164"),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeleteGet_Unknown_NotFound()
        {
            Assert.IsType<NotFoundResult>(await Create().Delete(LocationId));
        }

        [Fact]
        public async Task DeleteGet_Known_ShowsConfirm()
        {
            _locations.Setup(l => l.GetLocationDetailsAsync(LocationId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetLocationDetailsResponseData { Id = LocationId });

            Assert.IsType<LocationDetailsViewModel>(Assert.IsType<ViewResult>(await Create().Delete(LocationId)).Model);
        }

        [Fact]
        public async Task DeleteConfirmed_NothingDeleted_NotFound()
        {
            Assert.IsType<NotFoundResult>(await Create().DeleteConfirmed(LocationId));
        }

        [Fact]
        public async Task DeleteConfirmed_Deleted_Redirects()
        {
            LocationsController controller = Create();
            _locations.Setup(l => l.DeleteLocationAsync(LocationId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(LocationId));

            Assert.Equal(Messages.Location.DeletedMessage, controller.TempData[TempDataKeys.SuccessMessage]);
        }

        [Fact]
        public async Task EditGet_Unknown_NotFound()
        {
            Assert.IsType<NotFoundResult>(await Create().Edit(LocationId));
        }

        [Fact]
        public async Task EditGet_Known_ReturnsForm()
        {
            _locations.Setup(l => l.GetLocationForEditAsync(LocationId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetLocationForEditResponseData { Id = LocationId, City = "Plovdiv" });

            Assert.Equal("Plovdiv", Assert.IsType<LocationFormViewModel>(Assert.IsType<ViewResult>(await Create().Edit(LocationId)).Model).City);
        }

        [Fact]
        public async Task EditPost_IdMismatch_NotFound()
        {
            Assert.IsType<NotFoundResult>(await Create().Edit(LocationId, ValidForm(id: 7)));
        }

        [Fact]
        public async Task EditPost_InvalidModel_ReturnsForm()
        {
            LocationsController controller = Create();
            controller.ModelState.AddModelError("City", "The City field is required.");

            Assert.IsType<ViewResult>(await controller.Edit(LocationId, ValidForm()));
        }

        [Fact]
        public async Task EditPost_Duplicate_Rejected()
        {
            LocationsController controller = Create();
            _locations.Setup(l => l.LocationExistsAsync("Sofia", "Lozenets", LocationId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            Assert.IsType<ViewResult>(await controller.Edit(LocationId, SofiaForm()));

            Assert.Equal(Messages.Location.AlreadyExistsMessage, controller.ModelState[nameof(LocationFormViewModel.Neighborhood)]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task EditPost_PostalOtherCity_Rejected()
        {
            LocationsController controller = Create();
            _locations.Setup(l => l.GetCityByPostalCodeAsync("9000", LocationId, It.IsAny<CancellationToken>())).ReturnsAsync("Burgas");

            Assert.IsType<ViewResult>(await controller.Edit(LocationId, ValidForm()));

            Assert.Contains("Burgas", controller.ModelState[nameof(LocationFormViewModel.PostalCode)]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task EditPost_ServiceNotFound_NotFound()
        {
            _locations.Setup(l => l.UpdateLocationAsync(LocationId, It.IsAny<SaveLocationRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { NotFound = true });

            Assert.IsType<NotFoundResult>(await Create().Edit(LocationId, ValidForm()));
        }

        [Fact]
        public async Task EditPost_ServiceFailure_ShowsError()
        {
            LocationsController controller = Create();
            _locations.Setup(l => l.UpdateLocationAsync(LocationId, It.IsAny<SaveLocationRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Errors = new List<string> { "Another location already uses this name." } });

            Assert.IsType<ViewResult>(await controller.Edit(LocationId, ValidForm()));

            Assert.Equal(
                "Another location already uses this name.",
                controller.ModelState[nameof(LocationFormViewModel.Neighborhood)]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task EditPost_Success_RedirectsDetails()
        {
            LocationsController controller = Create();
            _locations.Setup(l => l.UpdateLocationAsync(LocationId, It.IsAny<SaveLocationRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            RedirectToActionResult result = Assert.IsType<RedirectToActionResult>(await controller.Edit(LocationId, ValidForm()));

            Assert.Equal(nameof(LocationsController.Details), result.ActionName);
            Assert.Equal(Messages.Location.UpdatedMessage, controller.TempData[TempDataKeys.SuccessMessage]);
        }
    }
}
