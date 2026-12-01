using System.Security.Claims;
using HomeHunt.Areas.Admin.Controllers;
using HomeHunt.Common;
using HomeHunt.Common.Enums;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Agents;
using HomeHunt.Service.Data.Dashboard;
using HomeHunt.Service.Data.Dashboard.Response;
using HomeHunt.Service.Data.Users;
using HomeHunt.Service.Data.Users.Request;
using HomeHunt.Service.Data.Users.Response;
using HomeHunt.Tests.TestSupport;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace HomeHunt.Tests.Web.Controllers
{
    public class DashboardControllerTests
    {
        private static DashboardController CreateController()
        {
            Mock<IDashboardService> dashboard = new Mock<IDashboardService>();
            dashboard.Setup(d => d.GetDashboardAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new GetDashboardResponseData
            {
                PropertyCount = 14,
                StatusCounts = new List<GetStatusCountResponseData>
                {
                    new GetStatusCountResponseData { Status = PropertyStatus.Sold, Count = 3 }
                },
                TopAgents = new List<GetDashboardAgentResponseData>
                {
                    new GetDashboardAgentResponseData { Id = 2, FirstName = "Elena", LastName = "Stoyanova", PropertyCount = 5 }
                }
            });

            return new DashboardController(dashboard.Object, WebTestSupport.Mapper).WithContext();
        }

        [Fact]
        public async Task Index_ShowsAllStatuses()
        {
            DashboardController controller = CreateController();

            ViewResult result = Assert.IsType<ViewResult>(await controller.Index());

            DashboardViewModel model = Assert.IsType<DashboardViewModel>(result.Model);
            Assert.Equal(Enum.GetValues<PropertyStatus>().Length, model.StatusCounts.Count);
            Assert.Equal(3, model.StatusCounts.Single(s => s.Status == PropertyStatus.Sold).Count);
            Assert.All(model.StatusCounts.Where(s => s.Status != PropertyStatus.Sold), s => Assert.Equal(0, s.Count));
        }

        [Fact]
        public async Task Index_ShowsTopAgents()
        {
            DashboardController controller = CreateController();

            ViewResult result = Assert.IsType<ViewResult>(await controller.Index());

            DashboardViewModel model = Assert.IsType<DashboardViewModel>(result.Model);
            Assert.Equal("Elena Stoyanova", Assert.Single(model.TopAgents).FullName);
        }

        [Fact]
        public void AdminControllers_HaveAdminPolicy()
        {
            AuthorizeAttribute? authorize = typeof(AdminControllerBase).GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().SingleOrDefault();
            AreaAttribute? area = typeof(AdminControllerBase).GetCustomAttributes(typeof(AreaAttribute), true).Cast<AreaAttribute>().SingleOrDefault();

            Assert.Equal(Policies.CanAccessAdmin, authorize?.Policy);
            Assert.Equal(Routes.AdminArea, area?.RouteValue);
            Assert.True(typeof(AdminControllerBase).IsAssignableFrom(typeof(DashboardController)));
            Assert.True(typeof(AdminControllerBase).IsAssignableFrom(typeof(UsersController)));
        }
    }

    public class UsersControllerTests
    {
        private const string CurrentId = "c0a8f7d2-3e15-4b6a-9d84-2f7b1e6a5c30";
        private const string TargetId = "7d3e9b14-52a8-4f06-b1c7-e84a20d95f63";
        private const string OtherAdminId = "a4f1c8e5-6b92-47d3-8e0a-3c5d7f1b9a28";
        private const string MissingId = "0b6d2f97-c1e4-4a58-9f73-d82e5a4c1b06";
        private const string AgentPhone = "+359879654321";

        private readonly Mock<IUserService> _users = new Mock<IUserService>();
        private readonly Mock<IAgentService> _agents = new Mock<IAgentService>();

        private UsersController Create()
        {
            return new UsersController(_users.Object, _agents.Object, WebTestSupport.Mapper)
                .WithContext(WebTestSupport.User(CurrentId, "admin@homehunt.bg", Roles.Administrator));
        }

        private void UserExists(string id, params string[] roles)
        {
            _users.Setup(u => u.GetUserAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetUserResponseData { Id = id, Email = "maria.georgieva@abv.bg", Roles = roles.ToList() });
        }

        private static ChangeRoleInputModel AgentInput()
        {
            return new ChangeRoleInputModel
            {
                NewRole = Roles.Agent,
                FirstName = "Elena",
                LastName = "Stoyanova",
                Phone = AgentPhone
            };
        }

        [Fact]
        public async Task Index_MarksCurrentUser()
        {
            _users.Setup(u => u.GetUsersAsync("petrov", 2, DisplayConstants.TablePageSize, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResponseData<GetUserResponseData>
                {
                    Items = new List<GetUserResponseData>
                    {
                        new GetUserResponseData { Id = CurrentId, Email = "admin@homehunt.bg" },
                        new GetUserResponseData { Id = TargetId, Email = "ivan.petrov@gmail.com" }
                    },
                    Page = 2,
                    TotalPages = 2
                });

            ViewResult result = Assert.IsType<ViewResult>(await Create().Index("petrov", 2));

            UserIndexViewModel model = Assert.IsType<UserIndexViewModel>(result.Model);
            Assert.Equal("petrov", model.Search);
            Assert.Equal(2, model.Pagination.CurrentPage);
            Assert.True(model.Items.Single(u => u.Id == CurrentId).IsCurrentUser);
            Assert.False(model.Items.Single(u => u.Id == TargetId).IsCurrentUser);
        }

        [Fact]
        public async Task ChangeRoleGet_OwnAccount_Redirects()
        {
            UsersController controller = Create();

            RedirectToActionResult result = Assert.IsType<RedirectToActionResult>(await controller.ChangeRole(CurrentId));

            Assert.Equal(nameof(UsersController.Index), result.ActionName);
            Assert.Equal(Messages.Admin.CannotChangeOwnAccountMessage, controller.TempData[TempDataKeys.ErrorMessage]);
        }

        [Fact]
        public async Task ChangeRoleGet_Unknown_NotFound()
        {
            Assert.IsType<NotFoundResult>(await Create().ChangeRole(MissingId));
        }

        [Fact]
        public async Task ChangeRoleGet_Known_ShowsCurrentRole()
        {
            _users.Setup(u => u.GetUserAsync(TargetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetUserResponseData
                {
                    Id = TargetId,
                    Email = "georgi.dimitrov@abv.bg",
                    Roles = new List<string> { Roles.Agent },
                    AgentId = 9
                });

            ViewResult result = Assert.IsType<ViewResult>(await Create().ChangeRole(TargetId));

            ChangeRoleViewModel model = Assert.IsType<ChangeRoleViewModel>(result.Model);
            Assert.Equal(Roles.Agent, model.CurrentRole);
            Assert.Equal(Roles.Agent, model.Input.NewRole);
            Assert.True(model.HasAgentProfile);
        }

        [Fact]
        public async Task ChangeRoleGet_Known_ListsAllRoles()
        {
            UserExists(TargetId, Roles.Agent);

            ViewResult result = Assert.IsType<ViewResult>(await Create().ChangeRole(TargetId));

            ChangeRoleViewModel model = Assert.IsType<ChangeRoleViewModel>(result.Model);
            Assert.Equal(Roles.All, model.RoleOptions.Select(o => o.Value));
        }

        [Fact]
        public async Task ChangeRolePost_OwnAccount_Redirects()
        {
            UsersController controller = Create();

            Assert.IsType<RedirectToActionResult>(await controller.ChangeRole(CurrentId, AgentInput()));

            Assert.Equal(Messages.Admin.CannotChangeOwnAccountMessage, controller.TempData[TempDataKeys.ErrorMessage]);
            _users.Verify(u => u.ChangeRoleAsync(It.IsAny<ChangeUserRoleRequestData>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ChangeRolePost_Unknown_NotFound()
        {
            Assert.IsType<NotFoundResult>(await Create().ChangeRole(MissingId, AgentInput()));
        }

        [Fact]
        public async Task ChangeRolePost_NewAgent_ChecksPhone()
        {
            UsersController controller = Create();
            UserExists(TargetId, Roles.User);
            _agents.Setup(a => a.PhoneExistsAsync(AgentPhone, 0, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            ViewResult result = Assert.IsType<ViewResult>(await controller.ChangeRole(TargetId, AgentInput()));

            Assert.Equal(Messages.Agent.PhoneTakenMessage, controller.ModelState["Input.Phone"]!.Errors[0].ErrorMessage);
            Assert.Equal(Roles.User, Assert.IsType<ChangeRoleViewModel>(result.Model).CurrentRole);
        }

        [Fact]
        public async Task ChangeRolePost_PhoneTaken_RoleNotChanged()
        {
            UsersController controller = Create();
            UserExists(TargetId, Roles.User);
            _agents.Setup(a => a.PhoneExistsAsync(AgentPhone, 0, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            await controller.ChangeRole(TargetId, AgentInput());

            _users.Verify(u => u.ChangeRoleAsync(It.IsAny<ChangeUserRoleRequestData>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ChangeRolePost_OtherRole_IgnoresAgentFields()
        {
            UsersController controller = Create();
            UserExists(TargetId, Roles.User);
            controller.ModelState.AddModelError("Input.FirstName", "The First name field is required.");
            controller.ModelState.AddModelError("Input.LastName", "The Last name field is required.");
            controller.ModelState.AddModelError("Input.Phone", "The Phone field is required.");
            controller.ModelState.AddModelError("Input.AgencyName", "Agency name is too short.");
            _users.Setup(u => u.ChangeRoleAsync(It.IsAny<ChangeUserRoleRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            RedirectToActionResult result = Assert.IsType<RedirectToActionResult>(
                await controller.ChangeRole(TargetId, new ChangeRoleInputModel { NewRole = Roles.Administrator }));

            Assert.Equal(nameof(UsersController.Index), result.ActionName);
            Assert.Equal(Messages.Admin.RoleChangedMessage, controller.TempData[TempDataKeys.SuccessMessage]);
        }

        [Fact]
        public async Task ChangeRolePost_OtherRole_SkipsPhoneCheck()
        {
            UsersController controller = Create();
            UserExists(TargetId, Roles.User);
            controller.ModelState.AddModelError("Input.Phone", "The Phone field is required.");
            _users.Setup(u => u.ChangeRoleAsync(It.IsAny<ChangeUserRoleRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            await controller.ChangeRole(TargetId, new ChangeRoleInputModel { NewRole = Roles.Administrator });

            _agents.Verify(a => a.PhoneExistsAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ChangeRolePost_HasProfile_SkipsDetails()
        {
            UsersController controller = Create();
            _users.Setup(u => u.GetUserAsync(TargetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetUserResponseData { Id = TargetId, Roles = new List<string> { Roles.User }, AgentId = 9 });
            controller.ModelState.AddModelError("Input.Phone", "The Phone field is required.");
            _users.Setup(u => u.ChangeRoleAsync(It.IsAny<ChangeUserRoleRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            Assert.IsType<RedirectToActionResult>(await controller.ChangeRole(TargetId, new ChangeRoleInputModel { NewRole = Roles.Agent }));
        }

        [Fact]
        public async Task ChangeRolePost_InvalidInput_ReturnsForm()
        {
            UsersController controller = Create();
            UserExists(TargetId, Roles.User);
            controller.ModelState.AddModelError("Input.NewRole", "The New role field is required.");

            Assert.IsType<ViewResult>(await controller.ChangeRole(TargetId, new ChangeRoleInputModel { NewRole = Roles.Administrator }));

            _users.Verify(u => u.ChangeRoleAsync(It.IsAny<ChangeUserRoleRequestData>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ChangeRolePost_ServiceFailure_ShowsErrors()
        {
            UsersController controller = Create();
            UserExists(TargetId, Roles.Agent);
            _users.Setup(u => u.ChangeRoleAsync(It.IsAny<ChangeUserRoleRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Errors = new List<string> { Messages.Admin.AgentHasPropertiesMessage } });

            Assert.IsType<ViewResult>(await controller.ChangeRole(TargetId, new ChangeRoleInputModel { NewRole = Roles.User }));

            Assert.Equal(Messages.Admin.AgentHasPropertiesMessage, controller.ModelState[string.Empty]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task ChangeRolePost_Success_SendsRole()
        {
            UsersController controller = Create();
            UserExists(TargetId, Roles.User);
            _agents.Setup(a => a.PhoneExistsAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
            _users.Setup(u => u.ChangeRoleAsync(It.IsAny<ChangeUserRoleRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            await controller.ChangeRole(TargetId, AgentInput());

            _users.Verify(u => u.ChangeRoleAsync(
                It.Is<ChangeUserRoleRequestData>(r => r.UserId == TargetId && r.NewRole == Roles.Agent && r.FirstName == "Elena" && r.Phone == AgentPhone),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeleteGet_OwnAccount_Redirects()
        {
            UsersController controller = Create();

            Assert.IsType<RedirectToActionResult>(await controller.Delete(CurrentId));

            Assert.Equal(Messages.Admin.CannotChangeOwnAccountMessage, controller.TempData[TempDataKeys.ErrorMessage]);
        }

        [Fact]
        public async Task DeleteGet_Unknown_NotFound()
        {
            Assert.IsType<NotFoundResult>(await Create().Delete(MissingId));
        }

        [Fact]
        public async Task DeleteGet_Admin_Refused()
        {
            UsersController controller = Create();
            UserExists(OtherAdminId, Roles.Administrator);

            Assert.IsType<RedirectToActionResult>(await controller.Delete(OtherAdminId));

            Assert.Equal(Messages.Admin.CannotDeleteAdministratorMessage, controller.TempData[TempDataKeys.ErrorMessage]);
        }

        [Fact]
        public async Task DeleteGet_User_ShowsConfirm()
        {
            UserExists(TargetId, Roles.User);

            ViewResult result = Assert.IsType<ViewResult>(await Create().Delete(TargetId));

            Assert.Equal(TargetId, Assert.IsType<UserListViewModel>(result.Model).Id);
        }

        [Fact]
        public async Task DeleteConfirmed_OwnAccount_Refused()
        {
            UsersController controller = Create();

            Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(CurrentId));

            Assert.Equal(Messages.Admin.CannotChangeOwnAccountMessage, controller.TempData[TempDataKeys.ErrorMessage]);
            _users.Verify(u => u.DeleteUserAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteConfirmed_ServiceFailure_JoinsErrors()
        {
            UsersController controller = Create();
            _users.Setup(u => u.DeleteUserAsync(TargetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Errors = new List<string> { "First.", "Second." } });

            Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(TargetId));

            Assert.Equal("First. Second.", controller.TempData[TempDataKeys.ErrorMessage]);
        }

        [Fact]
        public async Task DeleteConfirmed_Success_Redirects()
        {
            UsersController controller = Create();
            _users.Setup(u => u.DeleteUserAsync(TargetId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            RedirectToActionResult result = Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(TargetId));

            Assert.Equal(nameof(UsersController.Index), result.ActionName);
            Assert.Equal(Messages.Admin.UserDeletedMessage, controller.TempData[TempDataKeys.SuccessMessage]);
        }

        [Fact]
        public async Task ChangeRoleGet_SignedOut_NotOwnAccount()
        {
            UsersController controller = new UsersController(_users.Object, _agents.Object, WebTestSupport.Mapper)
                .WithContext(WebTestSupport.User(userId: null, email: null));
            UserExists(TargetId, Roles.User);

            Assert.IsType<ViewResult>(await controller.ChangeRole(TargetId));
        }
    }
}
