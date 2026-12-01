using HomeHunt.Common;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Agents;
using HomeHunt.Service.Data.Agents.Request;
using HomeHunt.Service.Data.Users.Request;
using HomeHunt.Service.Data.Users.Response;
using HomeHunt.Services;
using HomeHunt.Tests.TestSupport;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace HomeHunt.Tests.Services
{
    public class UserServiceTests
    {
        private const string IvanId = "7d3e9b52-0c14-4a68-b3f7-5e1a2d8c9f40";
        private const string MariaId = "e1a5c7f3-86b2-4d09-91ae-3b7c4f2d6a58";

        private readonly Mock<IUserRepository> _users = new Mock<IUserRepository>();
        private readonly Mock<IAgentRepository> _agents = new Mock<IAgentRepository>();
        private readonly Mock<IPropertyRepository> _properties = new Mock<IPropertyRepository>();
        private readonly Mock<IUnitOfWork> _unitOfWork = new Mock<IUnitOfWork>();
        private readonly Mock<IUnitOfWorkTransaction> _transaction = new Mock<IUnitOfWorkTransaction>();
        private readonly Mock<UserManager<IdentityUser>> _userManager = IdentityMocks.UserManager();
        private readonly Mock<IAgentService> _agentService = new Mock<IAgentService>();
        private readonly UserService _service;

        public UserServiceTests()
        {
            _unitOfWork.Setup(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(_transaction.Object);
            _userManager.Setup(m => m.GetRolesAsync(It.IsAny<IdentityUser>())).ReturnsAsync(new List<string>());
            _userManager.Setup(m => m.AddToRoleAsync(It.IsAny<IdentityUser>(), It.IsAny<string>())).ReturnsAsync(IdentityResult.Success);
            _userManager.Setup(m => m.RemoveFromRolesAsync(It.IsAny<IdentityUser>(), It.IsAny<IEnumerable<string>>())).ReturnsAsync(IdentityResult.Success);
            _userManager.Setup(m => m.UpdateSecurityStampAsync(It.IsAny<IdentityUser>())).ReturnsAsync(IdentityResult.Success);
            _userManager.Setup(m => m.DeleteAsync(It.IsAny<IdentityUser>())).ReturnsAsync(IdentityResult.Success);

            _service = new UserService(_users.Object, _agents.Object, _properties.Object, _unitOfWork.Object, _userManager.Object, _agentService.Object, TestMapper.Mapper);
        }

        private void UserHasRoles(IdentityUser user, params string[] roles)
        {
            _userManager.Setup(m => m.FindByIdAsync(user.Id)).ReturnsAsync(user);
            _userManager.Setup(m => m.GetRolesAsync(user)).ReturnsAsync(roles.ToList());
        }

        private static ChangeUserRoleRequestData RoleRequest(string userId, string role) => new ChangeUserRoleRequestData
        {
            UserId = userId,
            NewRole = role,
            FirstName = "Elena",
            LastName = "Stoyanova",
            Phone = "+359888123456"
        };

        [Fact]
        public async Task GetUsers_MapsSummariesWithRoles()
        {
            _users.Setup(u => u.GetPagedAsync("petrov", 2, 10, It.IsAny<CancellationToken>())).ReturnsAsync(new PagedResponseData<UserSummary>
            {
                Items = new List<UserSummary>
                {
                    new UserSummary { Id = IvanId, Email = "ivan.petrov@gmail.com", AgentId = 5, PropertyCount = 2 },
                    new UserSummary { Id = MariaId, Email = "maria.g@abv.bg" }
                },
                TotalCount = 12,
                Page = 2,
                TotalPages = 2
            });
            _users.Setup(u => u.GetRoleNamesAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<string, List<string>> { [IvanId] = new List<string> { Roles.Agent } });

            PagedResponseData<GetUserResponseData> page = await _service.GetUsersAsync("petrov", 2, 10);

            Assert.Equal(12, page.TotalCount);
            Assert.Equal(2, page.Page);
            Assert.Equal(2, page.TotalPages);
            Assert.Equal("ivan.petrov@gmail.com", page.Items[0].Email);
            Assert.Equal(5, page.Items[0].AgentId);
            Assert.Equal(2, page.Items[0].PropertyCount);
            Assert.Equal(new[] { Roles.Agent }, page.Items[0].Roles);
            Assert.Empty(page.Items[1].Roles);
        }

        [Fact]
        public async Task GetUser_ReturnsUserOrNull()
        {
            _users.Setup(u => u.GetAsync(MariaId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserSummary { Id = MariaId, Email = "maria.g@abv.bg" });
            _users.Setup(u => u.GetRoleNamesAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<string, List<string>> { [MariaId] = new List<string> { Roles.User } });

            GetUserResponseData? user = await _service.GetUserAsync(MariaId);

            Assert.Equal("maria.g@abv.bg", user!.Email);
            Assert.Equal(new[] { Roles.User }, user.Roles);
            Assert.Null(await _service.GetUserAsync("0b9f2c6d-71e4-4a83-8d15-c6e3a9b7f204"));
        }

        [Fact]
        public async Task ChangeRole_InvalidRoleRejected()
        {
            OperationResponseData result = await _service.ChangeRoleAsync(RoleRequest(IvanId, "Wizard"));

            Assert.Equal(Messages.Admin.RoleInvalidMessage, Assert.Single(result.Errors));
        }

        [Fact]
        public async Task ChangeRole_UnknownUserRejected()
        {
            OperationResponseData result = await _service.ChangeRoleAsync(RoleRequest(IvanId, Roles.Agent));

            Assert.Equal(Messages.Admin.UserNotFoundMessage, Assert.Single(result.Errors));
        }

        [Fact]
        public async Task ChangeRole_SameRoleDoesNothing()
        {
            IdentityUser user = new IdentityUser { Id = IvanId };
            UserHasRoles(user, Roles.User);

            OperationResponseData result = await _service.ChangeRoleAsync(RoleRequest(IvanId, Roles.User));

            Assert.True(result.Succeeded);
            _unitOfWork.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ChangeRole_PromoteCreatesProfile()
        {
            IdentityUser user = new IdentityUser { Id = IvanId };
            UserHasRoles(user, Roles.User);
            UpgradeToAgentRequestData? sent = null;
            _agentService.Setup(a => a.UpgradeToAgentAsync(It.IsAny<UpgradeToAgentRequestData>(), It.IsAny<CancellationToken>()))
                .Callback<UpgradeToAgentRequestData, CancellationToken>((r, _) => sent = r)
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            OperationResponseData result = await _service.ChangeRoleAsync(RoleRequest(IvanId, Roles.Agent));

            Assert.True(result.Succeeded);
            Assert.Equal(IvanId, sent!.UserId);
            Assert.Equal("Elena", sent.FirstName);
            Assert.Equal("+359888123456", sent.Phone);
            _userManager.Verify(m => m.UpdateSecurityStampAsync(user), Times.Once);
            _transaction.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ChangeRole_PromoteFailureNoCommit()
        {
            IdentityUser user = new IdentityUser { Id = IvanId };
            UserHasRoles(user, Roles.User);
            OperationResponseData failed = new OperationResponseData();
            failed.Errors.Add("This phone number is already used by another agent.");
            _agentService.Setup(a => a.UpgradeToAgentAsync(It.IsAny<UpgradeToAgentRequestData>(), It.IsAny<CancellationToken>())).ReturnsAsync(failed);

            OperationResponseData result = await _service.ChangeRoleAsync(RoleRequest(IvanId, Roles.Agent));

            Assert.False(result.Succeeded);
            Assert.Equal("This phone number is already used by another agent.", Assert.Single(result.Errors));
            _transaction.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ChangeRole_ExistingAgentKeepsProfile()
        {
            IdentityUser user = new IdentityUser { Id = IvanId };
            UserHasRoles(user, Roles.User);
            _agents.Setup(a => a.FindByUserIdAsync(IvanId, It.IsAny<CancellationToken>())).ReturnsAsync(new Agent { Id = 9 });

            OperationResponseData result = await _service.ChangeRoleAsync(RoleRequest(IvanId, Roles.Agent));

            Assert.True(result.Succeeded);
            _agentService.Verify(a => a.UpgradeToAgentAsync(It.IsAny<UpgradeToAgentRequestData>(), It.IsAny<CancellationToken>()), Times.Never);
            _userManager.Verify(m => m.AddToRoleAsync(user, Roles.Agent), Times.Once);
        }

        [Fact]
        public async Task ChangeRole_DemoteWithPropertiesRefused()
        {
            IdentityUser user = new IdentityUser { Id = IvanId };
            UserHasRoles(user, Roles.Agent);
            Agent agent = new Agent { Id = 9 };
            _agents.Setup(a => a.FindByUserIdAsync(IvanId, It.IsAny<CancellationToken>())).ReturnsAsync(agent);
            _properties.Setup(p => p.AgentHasPropertiesAsync(9, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            OperationResponseData result = await _service.ChangeRoleAsync(RoleRequest(IvanId, Roles.User));

            Assert.Equal(Messages.Admin.AgentHasPropertiesMessage, Assert.Single(result.Errors));
            _agents.Verify(a => a.Remove(It.IsAny<Agent>()), Times.Never);
            _transaction.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ChangeRole_DemoteRemovesProfile()
        {
            IdentityUser user = new IdentityUser { Id = IvanId };
            UserHasRoles(user, Roles.Agent);
            Agent agent = new Agent { Id = 9 };
            _agents.Setup(a => a.FindByUserIdAsync(IvanId, It.IsAny<CancellationToken>())).ReturnsAsync(agent);

            OperationResponseData result = await _service.ChangeRoleAsync(RoleRequest(IvanId, Roles.User));

            Assert.True(result.Succeeded);
            _agents.Verify(a => a.Remove(agent), Times.Once);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _userManager.Verify(m => m.RemoveFromRolesAsync(user, It.Is<IEnumerable<string>>(r => r.Single() == Roles.Agent)), Times.Once);
            _userManager.Verify(m => m.AddToRoleAsync(user, Roles.User), Times.Once);
            _transaction.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ChangeRole_IdentityFailureReturnsError()
        {
            IdentityUser user = new IdentityUser { Id = IvanId };
            UserHasRoles(user, Roles.User);
            _userManager.Setup(m => m.AddToRoleAsync(user, Roles.Administrator)).ReturnsAsync(IdentityMocks.Failed("Could not add the user to role"));

            OperationResponseData result = await _service.ChangeRoleAsync(RoleRequest(IvanId, Roles.Administrator));

            Assert.Equal("Could not add the user to role", Assert.Single(result.Errors));
            _transaction.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteUser_UnknownUserRejected()
        {
            OperationResponseData result = await _service.DeleteUserAsync(MariaId);

            Assert.Equal(Messages.Admin.UserNotFoundMessage, Assert.Single(result.Errors));
        }

        [Fact]
        public async Task DeleteUser_AdminRefused()
        {
            IdentityUser user = new IdentityUser { Id = MariaId };
            _userManager.Setup(m => m.FindByIdAsync(MariaId)).ReturnsAsync(user);
            _userManager.Setup(m => m.IsInRoleAsync(user, Roles.Administrator)).ReturnsAsync(true);

            OperationResponseData result = await _service.DeleteUserAsync(MariaId);

            Assert.Equal(Messages.Admin.CannotDeleteAdministratorMessage, Assert.Single(result.Errors));
            _userManager.Verify(m => m.DeleteAsync(It.IsAny<IdentityUser>()), Times.Never);
        }

        [Fact]
        public async Task DeleteUser_AgentGoesThroughAgentService()
        {
            _userManager.Setup(m => m.FindByIdAsync(IvanId)).ReturnsAsync(new IdentityUser { Id = IvanId });
            _agentService.Setup(a => a.GetAgentIdByUserIdAsync(IvanId, It.IsAny<CancellationToken>())).ReturnsAsync(9);

            OperationResponseData result = await _service.DeleteUserAsync(IvanId);

            Assert.True(result.Succeeded);
            _agentService.Verify(a => a.DeleteAgentAsync(9, It.IsAny<CancellationToken>()), Times.Once);
            _userManager.Verify(m => m.DeleteAsync(It.IsAny<IdentityUser>()), Times.Never);
        }

        [Fact]
        public async Task DeleteUser_PlainUserDeleted()
        {
            IdentityUser user = new IdentityUser { Id = MariaId };
            _userManager.Setup(m => m.FindByIdAsync(MariaId)).ReturnsAsync(user);

            OperationResponseData result = await _service.DeleteUserAsync(MariaId);

            Assert.True(result.Succeeded);
            _userManager.Verify(m => m.DeleteAsync(user), Times.Once);
        }

        [Fact]
        public async Task DeleteUser_IdentityFailureReturnsError()
        {
            IdentityUser user = new IdentityUser { Id = MariaId };
            _userManager.Setup(m => m.FindByIdAsync(MariaId)).ReturnsAsync(user);
            _userManager.Setup(m => m.DeleteAsync(user)).ReturnsAsync(IdentityMocks.Failed("Could not delete the user"));

            OperationResponseData result = await _service.DeleteUserAsync(MariaId);

            Assert.False(result.Succeeded);
            Assert.Equal("Could not delete the user", Assert.Single(result.Errors));
        }
    }
}
