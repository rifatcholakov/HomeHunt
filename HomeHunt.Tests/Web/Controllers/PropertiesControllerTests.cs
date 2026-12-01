using System.Security.Claims;
using HomeHunt.Common;
using HomeHunt.Controllers;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Agents;
using HomeHunt.Service.Data.Agents.Response;
using HomeHunt.Service.Data.Locations;
using HomeHunt.Service.Data.Locations.Response;
using HomeHunt.Service.Data.Properties;
using HomeHunt.Service.Data.Properties.Request;
using HomeHunt.Service.Data.Properties.Response;
using HomeHunt.Tests.TestSupport;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace HomeHunt.Tests.Web.Controllers
{
    public class PropertiesControllerTests
    {
        private const string AgentUserId = "5f2c1a3e-8b47-4d19-a6c2-91e0d3b7f542";
        private const string AdminUserId = "c0a8f7d2-3e15-4b6a-9d84-2f7b1e6a5c30";
        private const string OtherUserId = "e91b4d60-7a2f-4c83-b5d1-08f3a6c2e7b9";
        private const int SofiaLocationId = 4;
        private const int OwnAgentId = 12;
        private const int ListingId = 24;

        private readonly Mock<IPropertyService> _properties = new Mock<IPropertyService>();
        private readonly Mock<ILocationService> _locations = new Mock<ILocationService>();
        private readonly Mock<IAgentService> _agents = new Mock<IAgentService>();
        private readonly Mock<IAuthorizationService> _authorization = new Mock<IAuthorizationService>();

        private PropertiesController CreateController(ClaimsPrincipal? user = null)
        {
            _locations.Setup(l => l.GetCitiesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<string> { "Sofia", "Plovdiv", "Varna" });
            _locations.Setup(l => l.GetLocationOptionsAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<GetLocationOptionsResponseData>
                {
                    new GetLocationOptionsResponseData { Id = SofiaLocationId, Text = "Sofia, Lozenets" }
                });
            _agents.Setup(a => a.GetAgentOptionsAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<GetAgentOptionsResponseData>
                {
                    new GetAgentOptionsResponseData { Id = OwnAgentId, Text = "Ivan Petrov" }
                });
            _locations.Setup(l => l.LocationExistsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            _agents.Setup(a => a.AgentExistsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

            return new PropertiesController(_properties.Object, _locations.Object, _agents.Object, _authorization.Object, WebTestSupport.Mapper)
                .WithContext(user ?? WebTestSupport.User(AgentUserId, "ivan.petrov@gmail.com", Roles.Agent));
        }

        private void AuthorizeAs(string policy, bool succeeds)
        {
            _authorization
                .Setup(a => a.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object?>(), policy))
                .ReturnsAsync(succeeds ? AuthorizationResult.Success() : AuthorizationResult.Failed());
        }

        private void OwnAgentIs(int? agentId)
        {
            _agents.Setup(a => a.GetAgentIdByUserIdAsync(AgentUserId, It.IsAny<CancellationToken>())).ReturnsAsync(agentId);
        }

        private void OwnerCanEdit(int id = ListingId)
        {
            _properties.Setup(p => p.GetOwnerUserIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(AgentUserId);
            AuthorizeAs(Policies.CanModifyProperty, true);
            OwnAgentIs(OwnAgentId);
        }

        private void SearchReturnsPlovdivFlat()
        {
            _properties.Setup(p => p.SearchPropertiesAsync(It.IsAny<SearchPropertiesRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResponseData<GetPropertiesResponseData>
                {
                    Items = new List<GetPropertiesResponseData>
                    {
                        new GetPropertiesResponseData { Id = 3, Title = "Renovated flat in Kapana" }
                    },
                    Page = 2,
                    TotalPages = 4,
                    TotalCount = 31
                });
        }

        private static PropertyFormViewModel ValidForm(int id = 0)
        {
            return new PropertyFormViewModel
            {
                Id = id,
                Title = "Two-bedroom apartment in Lozenets",
                Description = "Bright apartment on the third floor, five minutes from the metro station",
                Price = 185000,
                Area = 82,
                Bedrooms = 2,
                Bathrooms = 1,
                LocationId = SofiaLocationId,
                AgentId = OwnAgentId
            };
        }

        private static IFormFile JpegFile(string name = "living-room.jpg")
        {
            return FormFiles.Create(name, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 });
        }

        [Fact]
        public async Task Index_ValidSearch_FillsResults()
        {
            PropertiesController controller = CreateController();
            SearchReturnsPlovdivFlat();

            ViewResult result = Assert.IsType<ViewResult>(await controller.Index(new PropertySearchViewModel { City = "Plovdiv", Page = 2 }));

            PropertySearchViewModel model = Assert.IsType<PropertySearchViewModel>(result.Model);
            Assert.Equal(new[] { "Sofia", "Plovdiv", "Varna" }, model.Cities);
            Assert.Equal(2, model.Page);
            Assert.Equal(4, model.TotalPages);
            Assert.Equal(31, model.TotalCount);
            Assert.Equal("Renovated flat in Kapana", Assert.Single(model.Properties).Title);
        }

        [Fact]
        public async Task Index_ValidSearch_PassesFiltersToService()
        {
            PropertiesController controller = CreateController();
            SearchReturnsPlovdivFlat();

            await controller.Index(new PropertySearchViewModel { City = "Plovdiv", Page = 2 });

            _properties.Verify(p => p.SearchPropertiesAsync(
                It.Is<SearchPropertiesRequestData>(r => r.City == "Plovdiv" && r.Page == 2),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Index_MinAboveMax_AddsPriceError()
        {
            PropertiesController controller = CreateController();

            ViewResult result = Assert.IsType<ViewResult>(await controller.Index(new PropertySearchViewModel { MinPrice = 250000, MaxPrice = 120000 }));

            Assert.False(controller.ModelState.IsValid);
            Assert.Contains(
                controller.ModelState[nameof(PropertySearchViewModel.MinPrice)]!.Errors,
                e => e.ErrorMessage == Messages.Property.MinPriceGreaterThanMaxMessage);
            Assert.Empty(((PropertySearchViewModel)result.Model!).Properties);
        }

        [Fact]
        public async Task Index_MinAboveMax_SkipsSearch()
        {
            PropertiesController controller = CreateController();

            await controller.Index(new PropertySearchViewModel { MinPrice = 250000, MaxPrice = 120000 });

            _properties.Verify(p => p.SearchPropertiesAsync(It.IsAny<SearchPropertiesRequestData>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Index_InvalidModel_SkipsSearch()
        {
            PropertiesController controller = CreateController();
            controller.ModelState.AddModelError("MinBedrooms", "Minimum bedrooms must be between 1 and 10.");

            await controller.Index(new PropertySearchViewModel());

            _properties.Verify(p => p.SearchPropertiesAsync(It.IsAny<SearchPropertiesRequestData>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Details_Unknown_NotFound()
        {
            PropertiesController controller = CreateController();

            Assert.IsType<NotFoundResult>(await controller.Details(99));
        }

        [Fact]
        public async Task Details_Known_ReturnsView()
        {
            PropertiesController controller = CreateController();
            _properties.Setup(p => p.GetPropertyDetailsAsync(8, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetPropertyDetailsResponseData
                {
                    Id = 8,
                    Title = "House with garden near Vitosha",
                    AgentFirstName = "Georgi"
                });

            ViewResult result = Assert.IsType<ViewResult>(await controller.Details(8));

            PropertyDetailsViewModel model = Assert.IsType<PropertyDetailsViewModel>(result.Model);
            Assert.Equal("House with garden near Vitosha", model.Title);
            Assert.Equal("Georgi", model.AgentFirstName);
        }

        [Fact]
        public async Task GetStartedListing_Agent_RedirectsCreate()
        {
            PropertiesController controller = CreateController();
            AuthorizeAs(Policies.CanManageProperties, true);

            RedirectToActionResult result = Assert.IsType<RedirectToActionResult>(await controller.GetStartedListing());

            Assert.Equal(nameof(PropertiesController.Create), result.ActionName);
        }

        [Fact]
        public async Task GetStartedListing_User_RedirectsUpgrade()
        {
            PropertiesController controller = CreateController(
                WebTestSupport.User(OtherUserId, "elena.stoyanova@abv.bg", Roles.User));
            AuthorizeAs(Policies.CanManageProperties, false);

            RedirectToPageResult result = Assert.IsType<RedirectToPageResult>(await controller.GetStartedListing());

            Assert.Equal(Routes.UpgradeToAgentPage, result.PageName);
            Assert.Equal(Routes.IdentityArea, result.RouteValues!["area"]);
        }

        [Fact]
        public async Task CreateGet_NoProfile_Forbidden()
        {
            PropertiesController controller = CreateController();
            OwnAgentIs(null);

            Assert.IsType<ForbidResult>(await controller.Create());
        }

        [Fact]
        public async Task CreateGet_Agent_UsesOwnAgent()
        {
            PropertiesController controller = CreateController();
            OwnAgentIs(OwnAgentId);

            ViewResult result = Assert.IsType<ViewResult>(await controller.Create());

            PropertyFormViewModel model = Assert.IsType<PropertyFormViewModel>(result.Model);
            Assert.Equal(OwnAgentId, model.AgentId);
            Assert.False(model.CanChooseAgent);
            Assert.Empty(model.Agents);
        }

        [Fact]
        public async Task CreateGet_Agent_LoadsLocations()
        {
            PropertiesController controller = CreateController();
            OwnAgentIs(OwnAgentId);

            ViewResult result = Assert.IsType<ViewResult>(await controller.Create());

            PropertyFormViewModel model = Assert.IsType<PropertyFormViewModel>(result.Model);
            Assert.Equal("Sofia, Lozenets", Assert.Single(model.Locations).Text);
            Assert.Equal(SofiaLocationId.ToString(), model.Locations[0].Value);
        }

        [Fact]
        public async Task CreateGet_Admin_CanChooseAgent()
        {
            PropertiesController controller = CreateController(
                WebTestSupport.User(AdminUserId, "admin@homehunt.bg", Roles.Administrator));

            ViewResult result = Assert.IsType<ViewResult>(await controller.Create());

            PropertyFormViewModel model = Assert.IsType<PropertyFormViewModel>(result.Model);
            Assert.True(model.CanChooseAgent);
            Assert.Equal("Ivan Petrov", Assert.Single(model.Agents).Text);
            _agents.Verify(a => a.GetAgentIdByUserIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreatePost_NoProfile_Forbidden()
        {
            PropertiesController controller = CreateController();
            OwnAgentIs(null);

            Assert.IsType<ForbidResult>(await controller.Create(ValidForm()));
        }

        [Fact]
        public async Task CreatePost_ForcesOwnAgent()
        {
            PropertiesController controller = CreateController();
            OwnAgentIs(3);
            _properties.Setup(p => p.CreatePropertyAsync(It.IsAny<SavePropertyRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });
            PropertyFormViewModel form = ValidForm();
            form.AgentId = 999;

            IActionResult result = await controller.Create(form);

            Assert.IsType<RedirectToActionResult>(result);
            _properties.Verify(p => p.CreatePropertyAsync(
                It.Is<SavePropertyRequestData>(r => r.AgentId == 3),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreatePost_Success_RedirectsToIndex()
        {
            PropertiesController controller = CreateController();
            OwnAgentIs(OwnAgentId);
            _properties.Setup(p => p.CreatePropertyAsync(It.IsAny<SavePropertyRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });
            PropertyFormViewModel form = ValidForm();
            form.NewImages.Add(JpegFile());
            form.ImageOrder.Add("n0");

            RedirectToActionResult result = Assert.IsType<RedirectToActionResult>(await controller.Create(form));

            Assert.Equal(nameof(PropertiesController.Index), result.ActionName);
            Assert.Equal(Messages.Property.CreatedMessage, controller.TempData[TempDataKeys.SuccessMessage]);
        }

        [Fact]
        public async Task CreatePost_Success_SendsImages()
        {
            PropertiesController controller = CreateController();
            OwnAgentIs(OwnAgentId);
            _properties.Setup(p => p.CreatePropertyAsync(It.IsAny<SavePropertyRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });
            PropertyFormViewModel form = ValidForm();
            form.NewImages.Add(JpegFile());
            form.ImageOrder.Add("n0");

            await controller.Create(form);

            _properties.Verify(p => p.CreatePropertyAsync(
                It.Is<SavePropertyRequestData>(r => r.NewImages.Count == 1 && r.ImageOrder.Count == 1 && r.ImageOrder[0].NewImageIndex == 0),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreatePost_UnknownLocationAgent_Rejected()
        {
            PropertiesController controller = CreateController(
                WebTestSupport.User(AdminUserId, "admin@homehunt.bg", Roles.Administrator));
            _locations.Setup(l => l.LocationExistsAsync(SofiaLocationId, It.IsAny<CancellationToken>())).ReturnsAsync(false);
            _agents.Setup(a => a.AgentExistsAsync(OwnAgentId, It.IsAny<CancellationToken>())).ReturnsAsync(false);

            ViewResult result = Assert.IsType<ViewResult>(await controller.Create(ValidForm()));

            Assert.Equal(Messages.Property.LocationInvalidMessage, controller.ModelState[nameof(PropertyFormViewModel.LocationId)]!.Errors[0].ErrorMessage);
            Assert.Equal(Messages.Property.AgentInvalidMessage, controller.ModelState[nameof(PropertyFormViewModel.AgentId)]!.Errors[0].ErrorMessage);
            Assert.Equal("Sofia, Lozenets", Assert.Single(((PropertyFormViewModel)result.Model!).Locations).Text);
        }

        [Fact]
        public async Task CreatePost_UnknownLocationAgent_NotSaved()
        {
            PropertiesController controller = CreateController(
                WebTestSupport.User(AdminUserId, "admin@homehunt.bg", Roles.Administrator));
            _locations.Setup(l => l.LocationExistsAsync(SofiaLocationId, It.IsAny<CancellationToken>())).ReturnsAsync(false);
            _agents.Setup(a => a.AgentExistsAsync(OwnAgentId, It.IsAny<CancellationToken>())).ReturnsAsync(false);

            await controller.Create(ValidForm());

            _properties.Verify(p => p.CreatePropertyAsync(It.IsAny<SavePropertyRequestData>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreatePost_BadImage_Rejected()
        {
            PropertiesController controller = CreateController();
            OwnAgentIs(OwnAgentId);
            PropertyFormViewModel form = ValidForm();
            form.NewImages.Add(FormFiles.Create("viewing-notes.txt", new byte[] { 1, 2, 3 }));

            Assert.IsType<ViewResult>(await controller.Create(form));

            Assert.Single(controller.ModelState[nameof(PropertyFormViewModel.NewImages)]!.Errors);
            _properties.Verify(p => p.CreatePropertyAsync(It.IsAny<SavePropertyRequestData>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreatePost_InvalidModel_ReturnsForm()
        {
            PropertiesController controller = CreateController();
            OwnAgentIs(OwnAgentId);
            controller.ModelState.AddModelError("Title", "The Title field is required.");

            ViewResult result = Assert.IsType<ViewResult>(await controller.Create(ValidForm()));

            Assert.NotEmpty(((PropertyFormViewModel)result.Model!).Locations);
        }

        [Fact]
        public async Task CreatePost_ServiceFailure_ShowsErrors()
        {
            PropertiesController controller = CreateController();
            OwnAgentIs(OwnAgentId);
            _properties.Setup(p => p.CreatePropertyAsync(It.IsAny<SavePropertyRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Errors = new List<string> { "Image upload failed.", "Please try again later." } });

            Assert.IsType<ViewResult>(await controller.Create(ValidForm()));

            Assert.Equal(
                new[] { "Image upload failed.", "Please try again later." },
                controller.ModelState[string.Empty]!.Errors.Select(e => e.ErrorMessage));
        }

        [Fact]
        public async Task EditGet_Unknown_NotFound()
        {
            PropertiesController controller = CreateController();

            Assert.IsType<NotFoundResult>(await controller.Edit(ListingId));
        }

        [Fact]
        public async Task EditGet_NotOwner_Forbidden()
        {
            PropertiesController controller = CreateController();
            _properties.Setup(p => p.GetOwnerUserIdAsync(ListingId, It.IsAny<CancellationToken>())).ReturnsAsync(OtherUserId);
            AuthorizeAs(Policies.CanModifyProperty, false);

            Assert.IsType<ForbidResult>(await controller.Edit(ListingId));
        }

        [Fact]
        public async Task EditGet_PropertyGone_NotFound()
        {
            PropertiesController controller = CreateController();
            _properties.Setup(p => p.GetOwnerUserIdAsync(ListingId, It.IsAny<CancellationToken>())).ReturnsAsync(AgentUserId);
            AuthorizeAs(Policies.CanModifyProperty, true);

            Assert.IsType<NotFoundResult>(await controller.Edit(ListingId));
        }

        [Fact]
        public async Task EditGet_Owner_ReturnsForm()
        {
            PropertiesController controller = CreateController();
            _properties.Setup(p => p.GetOwnerUserIdAsync(ListingId, It.IsAny<CancellationToken>())).ReturnsAsync(AgentUserId);
            AuthorizeAs(Policies.CanModifyProperty, true);
            _properties.Setup(p => p.GetPropertyForEditAsync(ListingId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetPropertyForEditResponseData
                {
                    Id = ListingId,
                    Title = "Studio near Sea Garden",
                    LocationId = SofiaLocationId,
                    AgentId = OwnAgentId
                });

            ViewResult result = Assert.IsType<ViewResult>(await controller.Edit(ListingId));

            PropertyFormViewModel model = Assert.IsType<PropertyFormViewModel>(result.Model);
            Assert.Equal("Studio near Sea Garden", model.Title);
            Assert.NotEmpty(model.Locations);
        }

        [Fact]
        public async Task EditPost_IdMismatch_NotFound()
        {
            PropertiesController controller = CreateController();

            Assert.IsType<NotFoundResult>(await controller.Edit(ListingId, ValidForm(id: ListingId + 1)));
        }

        [Fact]
        public async Task EditPost_NotOwner_Forbidden()
        {
            PropertiesController controller = CreateController();
            _properties.Setup(p => p.GetOwnerUserIdAsync(ListingId, It.IsAny<CancellationToken>())).ReturnsAsync(OtherUserId);
            AuthorizeAs(Policies.CanModifyProperty, false);

            Assert.IsType<ForbidResult>(await controller.Edit(ListingId, ValidForm(id: ListingId)));
        }

        [Fact]
        public async Task EditPost_NoProfile_Forbidden()
        {
            PropertiesController controller = CreateController();
            _properties.Setup(p => p.GetOwnerUserIdAsync(ListingId, It.IsAny<CancellationToken>())).ReturnsAsync(AgentUserId);
            AuthorizeAs(Policies.CanModifyProperty, true);
            OwnAgentIs(null);

            Assert.IsType<ForbidResult>(await controller.Edit(ListingId, ValidForm(id: ListingId)));
        }

        [Fact]
        public async Task EditPost_InvalidModel_ReloadsImages()
        {
            PropertiesController controller = CreateController();
            OwnerCanEdit();
            controller.ModelState.AddModelError("Title", "The Title field is required.");
            _properties.Setup(p => p.GetPropertyForEditAsync(ListingId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetPropertyForEditResponseData
                {
                    Id = ListingId,
                    Images = new List<GetPropertyImageResponseData>
                    {
                        new GetPropertyImageResponseData
                        {
                            Id = 42,
                            Url = "https://res.cloudinary.com/homehunt/image/upload/v1/lozenets-kitchen.jpg"
                        }
                    }
                });

            ViewResult result = Assert.IsType<ViewResult>(await controller.Edit(ListingId, ValidForm(id: ListingId)));

            PropertyImageViewModel image = Assert.Single(((PropertyFormViewModel)result.Model!).Images);
            Assert.Equal(42, image.Id);
        }

        [Fact]
        public async Task EditPost_InvalidModelGone_NoImages()
        {
            PropertiesController controller = CreateController();
            OwnerCanEdit();
            controller.ModelState.AddModelError("Title", "The Title field is required.");

            ViewResult result = Assert.IsType<ViewResult>(await controller.Edit(ListingId, ValidForm(id: ListingId)));

            Assert.Empty(((PropertyFormViewModel)result.Model!).Images);
        }

        [Fact]
        public async Task EditPost_ServiceNotFound_NotFound()
        {
            PropertiesController controller = CreateController();
            OwnerCanEdit();
            _properties.Setup(p => p.UpdatePropertyAsync(ListingId, It.IsAny<UpdatePropertyRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { NotFound = true });

            Assert.IsType<NotFoundResult>(await controller.Edit(ListingId, ValidForm(id: ListingId)));
        }

        [Fact]
        public async Task EditPost_ServiceFailure_ShowsErrors()
        {
            PropertiesController controller = CreateController();
            OwnerCanEdit();
            _properties.Setup(p => p.UpdatePropertyAsync(ListingId, It.IsAny<UpdatePropertyRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Errors = new List<string> { "Could not save the listing." } });

            Assert.IsType<ViewResult>(await controller.Edit(ListingId, ValidForm(id: ListingId)));

            Assert.Equal("Could not save the listing.", controller.ModelState[string.Empty]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task EditPost_Success_RedirectsDetails()
        {
            PropertiesController controller = CreateController();
            OwnerCanEdit();
            _properties.Setup(p => p.UpdatePropertyAsync(ListingId, It.IsAny<UpdatePropertyRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });
            PropertyFormViewModel form = ValidForm(id: ListingId);
            form.RemoveImageIds.Add(9);
            form.ImageOrder.AddRange(new[] { "e17", "n0", "junk", "e" });

            RedirectToActionResult result = Assert.IsType<RedirectToActionResult>(await controller.Edit(ListingId, form));

            Assert.Equal(nameof(PropertiesController.Details), result.ActionName);
            Assert.Equal(ListingId, result.RouteValues!["id"]);
            Assert.Equal(Messages.Property.UpdatedMessage, controller.TempData[TempDataKeys.SuccessMessage]);
        }

        [Fact]
        public async Task EditPost_Success_SendsImageChanges()
        {
            PropertiesController controller = CreateController();
            OwnerCanEdit();
            _properties.Setup(p => p.UpdatePropertyAsync(ListingId, It.IsAny<UpdatePropertyRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });
            PropertyFormViewModel form = ValidForm(id: ListingId);
            form.RemoveImageIds.Add(9);
            form.ImageOrder.AddRange(new[] { "e17", "n0", "junk", "e" });

            await controller.Edit(ListingId, form);

            _properties.Verify(p => p.UpdatePropertyAsync(
                ListingId,
                It.Is<UpdatePropertyRequestData>(r => r.RemoveImageIds.Contains(9) && r.ImageOrder.Count == 2 && r.ImageOrder[0].ExistingImageId == 17),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeleteGet_Unknown_NotFound()
        {
            PropertiesController controller = CreateController();

            Assert.IsType<NotFoundResult>(await controller.Delete(ListingId));
        }

        [Fact]
        public async Task DeleteGet_NotOwner_Forbidden()
        {
            PropertiesController controller = CreateController();
            _properties.Setup(p => p.GetOwnerUserIdAsync(ListingId, It.IsAny<CancellationToken>())).ReturnsAsync(OtherUserId);
            AuthorizeAs(Policies.CanModifyProperty, false);

            Assert.IsType<ForbidResult>(await controller.Delete(ListingId));
        }

        [Fact]
        public async Task DeleteGet_PropertyGone_NotFound()
        {
            PropertiesController controller = CreateController();
            OwnerCanEdit();

            Assert.IsType<NotFoundResult>(await controller.Delete(ListingId));
        }

        [Fact]
        public async Task DeleteGet_Owner_ShowsConfirm()
        {
            PropertiesController controller = CreateController();
            OwnerCanEdit();
            _properties.Setup(p => p.GetPropertyDetailsAsync(ListingId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetPropertyDetailsResponseData { Id = ListingId, Title = "Office in Burgas center" });

            ViewResult result = Assert.IsType<ViewResult>(await controller.Delete(ListingId));

            Assert.Equal("Office in Burgas center", Assert.IsType<PropertyDetailsViewModel>(result.Model).Title);
        }

        [Fact]
        public async Task DeleteConfirmed_NotOwner_Forbidden()
        {
            PropertiesController controller = CreateController();
            _properties.Setup(p => p.GetOwnerUserIdAsync(ListingId, It.IsAny<CancellationToken>())).ReturnsAsync(OtherUserId);
            AuthorizeAs(Policies.CanModifyProperty, false);

            Assert.IsType<ForbidResult>(await controller.DeleteConfirmed(ListingId));

            _properties.Verify(p => p.DeletePropertyAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteConfirmed_NothingDeleted_NotFound()
        {
            PropertiesController controller = CreateController();
            OwnerCanEdit();

            Assert.IsType<NotFoundResult>(await controller.DeleteConfirmed(ListingId));
        }

        [Fact]
        public async Task DeleteConfirmed_Owner_Redirects()
        {
            PropertiesController controller = CreateController();
            OwnerCanEdit();
            _properties.Setup(p => p.DeletePropertyAsync(ListingId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            RedirectToActionResult result = Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(ListingId));

            Assert.Equal(nameof(PropertiesController.Index), result.ActionName);
            Assert.Equal(Messages.Property.DeletedMessage, controller.TempData[TempDataKeys.SuccessMessage]);
        }
    }
}
