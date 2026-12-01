using HomeHunt.Common;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Agents.Request;
using HomeHunt.Service.Data.Agents.Response;
using HomeHunt.Services;
using HomeHunt.Tests.TestSupport;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace HomeHunt.Tests.Services
{
    public class AgentServiceTests
    {
        private const string UserId = "3f6b1d84-9a27-4c05-8e1b-d2a47c9f6e10";

        private readonly Mock<IAgentRepository> _agents = new Mock<IAgentRepository>();
        private readonly Mock<IPropertyRepository> _properties = new Mock<IPropertyRepository>();
        private readonly Mock<IUnitOfWork> _unitOfWork = new Mock<IUnitOfWork>();
        private readonly Mock<UserManager<IdentityUser>> _userManager = IdentityMocks.UserManager();
        private readonly Mock<IPropertyImageManager> _images = new Mock<IPropertyImageManager>();
        private readonly AgentService _service;

        public AgentServiceTests()
        {
            _userManager.Setup(m => m.GetRolesAsync(It.IsAny<IdentityUser>())).ReturnsAsync(new List<string>());
            _userManager.Setup(m => m.AddToRoleAsync(It.IsAny<IdentityUser>(), It.IsAny<string>())).ReturnsAsync(IdentityResult.Success);
            _userManager.Setup(m => m.RemoveFromRolesAsync(It.IsAny<IdentityUser>(), It.IsAny<IEnumerable<string>>())).ReturnsAsync(IdentityResult.Success);
            _userManager.Setup(m => m.DeleteAsync(It.IsAny<IdentityUser>())).ReturnsAsync(IdentityResult.Success);

            _service = new AgentService(_agents.Object, _properties.Object, _unitOfWork.Object, _userManager.Object, _images.Object, TestMapper.Mapper);
        }

        private static CreateAgentRequestData CreateRequest() => new CreateAgentRequestData
        {
            Email = "Georgi.Dimitrov@Abv.bg",
            Password = "Parola#2024",
            FirstName = "georgi",
            LastName = "dimitrov",
            Phone = "+359899654321",
            AgencyName = "Sofia Estates"
        };

        private static UpgradeToAgentRequestData UpgradeRequest() => new UpgradeToAgentRequestData
        {
            UserId = UserId,
            FirstName = "maria",
            LastName = "georgieva",
            Phone = "+359887112233"
        };

        private static DataUpdateException DuplicatePhone()
        {
            return new DataUpdateException("Duplicate value in unique index", new Exception("IX_Agents_Phone")) { IsDuplicate = true };
        }

        [Fact]
        public async Task Reads_ReturnAgentData()
        {
            PagedResponseData<GetAllAgentsResponseData> page = new PagedResponseData<GetAllAgentsResponseData>();
            GetAgentDetailsResponseData details = new GetAgentDetailsResponseData();
            GetAgentForEditResponseData forEdit = new GetAgentForEditResponseData();
            List<GetAgentOptionsResponseData> options = new List<GetAgentOptionsResponseData>();
            _agents.Setup(a => a.GetPagedAsync<GetAllAgentsResponseData>(2, 5, It.IsAny<CancellationToken>())).ReturnsAsync(page);
            _agents.Setup(a => a.GetAsync<GetAgentDetailsResponseData>(8, It.IsAny<CancellationToken>())).ReturnsAsync(details);
            _agents.Setup(a => a.GetAsync<GetAgentForEditResponseData>(8, It.IsAny<CancellationToken>())).ReturnsAsync(forEdit);
            _agents.Setup(a => a.GetAllAsync<GetAgentOptionsResponseData>(It.IsAny<CancellationToken>())).ReturnsAsync(options);

            Assert.Same(page, await _service.GetAllAgentsAsync(2, 5));
            Assert.Same(details, await _service.GetAgentDetailsAsync(8));
            Assert.Same(forEdit, await _service.GetAgentForEditAsync(8));
            Assert.Same(options, await _service.GetAgentOptionsAsync());
        }

        [Fact]
        public async Task Reads_ReturnChecks()
        {
            _agents.Setup(a => a.ExistsAsync(8, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            _agents.Setup(a => a.GetIdByUserIdAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(9);
            _agents.Setup(a => a.PhoneExistsAsync("+359888123456", 4, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            Assert.True(await _service.AgentExistsAsync(8));
            Assert.Equal(9, await _service.GetAgentIdByUserIdAsync(UserId));
            Assert.True(await _service.PhoneExistsAsync("+359888123456", 4));
        }

        [Fact]
        public async Task EmailExists_ChecksUsers()
        {
            _userManager.Setup(m => m.FindByEmailAsync("ivan.petrov@gmail.com")).ReturnsAsync(new IdentityUser());

            Assert.True(await _service.EmailExistsAsync("ivan.petrov@gmail.com"));
            Assert.False(await _service.EmailExistsAsync("maria.g@abv.bg"));
        }

        [Fact]
        public async Task Update_UnknownAgentReturnsNotFound()
        {
            OperationResponseData result = await _service.UpdateAgentAsync(8, new AgentProfileRequestData());

            Assert.True(result.NotFound);
        }

        [Fact]
        public async Task Update_MapsProfile()
        {
            Agent agent = new Agent { Id = 8, UserId = UserId, FirstName = "Stefan", LastName = "Todorov", Phone = "+359877000111" };
            _agents.Setup(a => a.FindAsync(8, It.IsAny<CancellationToken>())).ReturnsAsync(agent);

            OperationResponseData result = await _service.UpdateAgentAsync(8, new AgentProfileRequestData
            {
                FirstName = "ivan",
                LastName = "petrov",
                Phone = "+359888123456",
                AgencyName = "Imoti Plus"
            });

            Assert.True(result.Succeeded);
            Assert.Equal("Ivan", agent.FirstName);
            Assert.Equal("Petrov", agent.LastName);
            Assert.Equal("+359888123456", agent.Phone);
            Assert.Equal("Imoti Plus", agent.AgencyName);
            Assert.Equal(UserId, agent.UserId);
        }

        [Fact]
        public async Task Update_DuplicatePhoneReturnsError()
        {
            _agents.Setup(a => a.FindAsync(8, It.IsAny<CancellationToken>())).ReturnsAsync(new Agent { Id = 8 });
            _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(DuplicatePhone());

            OperationResponseData result = await _service.UpdateAgentAsync(8, new AgentProfileRequestData());

            Assert.False(result.Succeeded);
            Assert.Equal(Messages.Agent.PhoneTakenMessage, Assert.Single(result.Errors));
        }

        [Fact]
        public async Task Create_SetsRoleAndSavesProfile()
        {
            IdentityUser? created = null;
            _userManager.Setup(m => m.CreateAsync(It.IsAny<IdentityUser>(), "Parola#2024"))
                .Callback<IdentityUser, string>((u, _) => created = u)
                .ReturnsAsync(IdentityResult.Success);
            Agent? added = null;
            _agents.Setup(a => a.Add(It.IsAny<Agent>())).Callback<Agent>(a => added = a);

            OperationResponseData result = await _service.CreateAgentAsync(CreateRequest());

            Assert.True(result.Succeeded);
            Assert.Equal("georgi.dimitrov@abv.bg", created!.Email);
            Assert.Equal("georgi.dimitrov@abv.bg", created.UserName);
            _userManager.Verify(m => m.AddToRoleAsync(created, Roles.Agent), Times.Once);
            Assert.Equal("Georgi", added!.FirstName);
            Assert.Equal("Dimitrov", added.LastName);
            Assert.Equal(created.Id, added.UserId);
            Assert.Equal("Sofia Estates", added.AgencyName);
        }

        [Fact]
        public async Task Create_IdentityErrorStops()
        {
            _userManager.Setup(m => m.CreateAsync(It.IsAny<IdentityUser>(), It.IsAny<string>()))
                .ReturnsAsync(IdentityMocks.Failed("Passwords must have at least one digit"));

            OperationResponseData result = await _service.CreateAgentAsync(CreateRequest());

            Assert.False(result.Succeeded);
            Assert.Equal("Passwords must have at least one digit", Assert.Single(result.Errors));
            _agents.Verify(a => a.Add(It.IsAny<Agent>()), Times.Never);
        }

        [Fact]
        public async Task Create_RoleFailureDeletesAccount()
        {
            _userManager.Setup(m => m.CreateAsync(It.IsAny<IdentityUser>(), It.IsAny<string>())).ReturnsAsync(IdentityResult.Success);
            _userManager.Setup(m => m.AddToRoleAsync(It.IsAny<IdentityUser>(), It.IsAny<string>()))
                .ReturnsAsync(IdentityMocks.Failed("Role AGENT does not exist"));

            OperationResponseData result = await _service.CreateAgentAsync(CreateRequest());

            Assert.False(result.Succeeded);
            Assert.Equal("Role AGENT does not exist", Assert.Single(result.Errors));
            _userManager.Verify(m => m.DeleteAsync(It.IsAny<IdentityUser>()), Times.Once);
            _agents.Verify(a => a.Add(It.IsAny<Agent>()), Times.Never);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Create_SaveFailureUndoesAccount(bool duplicate)
        {
            _userManager.Setup(m => m.CreateAsync(It.IsAny<IdentityUser>(), It.IsAny<string>())).ReturnsAsync(IdentityResult.Success);
            _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new DataUpdateException("Could not save agent", new Exception("Connection lost")) { IsDuplicate = duplicate });

            OperationResponseData result = await _service.CreateAgentAsync(CreateRequest());

            Assert.False(result.Succeeded);
            Assert.Equal(duplicate ? Messages.Agent.PhoneTakenMessage : Messages.Agent.SaveFailedMessage, Assert.Single(result.Errors));
            _agents.Verify(a => a.Remove(It.IsAny<Agent>()), Times.Once);
            _userManager.Verify(m => m.DeleteAsync(It.IsAny<IdentityUser>()), Times.Once);
        }

        [Fact]
        public async Task Upgrade_UnknownUserFails()
        {
            OperationResponseData result = await _service.UpgradeToAgentAsync(UpgradeRequest());

            Assert.False(result.Succeeded);
            Assert.Equal(Messages.Agent.SaveFailedMessage, Assert.Single(result.Errors));
        }

        [Fact]
        public async Task Upgrade_ExistingAgentFails()
        {
            IdentityUser user = new IdentityUser { Id = UserId };
            _userManager.Setup(m => m.FindByIdAsync(UserId)).ReturnsAsync(user);
            _agents.Setup(a => a.ExistsForUserAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            OperationResponseData result = await _service.UpgradeToAgentAsync(UpgradeRequest());

            Assert.Equal(Messages.Agent.AlreadyAgentMessage, Assert.Single(result.Errors));
        }

        [Fact]
        public async Task Upgrade_RoleFailureReturnsError()
        {
            _userManager.Setup(m => m.FindByIdAsync(UserId)).ReturnsAsync(new IdentityUser { Id = UserId });
            _userManager.Setup(m => m.AddToRoleAsync(It.IsAny<IdentityUser>(), Roles.Agent))
                .ReturnsAsync(IdentityMocks.Failed("Role AGENT does not exist"));

            OperationResponseData result = await _service.UpgradeToAgentAsync(UpgradeRequest());

            Assert.Equal("Role AGENT does not exist", Assert.Single(result.Errors));
            _agents.Verify(a => a.Add(It.IsAny<Agent>()), Times.Never);
        }

        [Fact]
        public async Task Upgrade_AddsRoleAndProfile()
        {
            IdentityUser user = new IdentityUser { Id = UserId };
            _userManager.Setup(m => m.FindByIdAsync(UserId)).ReturnsAsync(user);
            Agent? added = null;
            _agents.Setup(a => a.Add(It.IsAny<Agent>())).Callback<Agent>(a => added = a);

            OperationResponseData result = await _service.UpgradeToAgentAsync(UpgradeRequest());

            Assert.True(result.Succeeded);
            _userManager.Verify(m => m.AddToRoleAsync(user, Roles.Agent), Times.Once);
            Assert.Equal(UserId, added!.UserId);
            Assert.Equal("Maria", added.FirstName);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Upgrade_SaveFailureRestoresRole(bool duplicate)
        {
            IdentityUser user = new IdentityUser { Id = UserId };
            _userManager.Setup(m => m.FindByIdAsync(UserId)).ReturnsAsync(user);
            _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new DataUpdateException("Could not save agent", new Exception("Connection lost")) { IsDuplicate = duplicate });

            OperationResponseData result = await _service.UpgradeToAgentAsync(UpgradeRequest());

            Assert.False(result.Succeeded);
            Assert.Equal(duplicate ? Messages.Agent.PhoneTakenMessage : Messages.Agent.SaveFailedMessage, Assert.Single(result.Errors));
            _agents.Verify(a => a.Remove(It.IsAny<Agent>()), Times.Once);
            _userManager.Verify(m => m.AddToRoleAsync(user, Roles.User), Times.Once);
        }

        [Fact]
        public async Task Delete_UnknownAgentReturnsFalse()
        {
            Assert.False(await _service.DeleteAgentAsync(8));
            _userManager.Verify(m => m.DeleteAsync(It.IsAny<IdentityUser>()), Times.Never);
        }

        [Fact]
        public async Task Delete_RemovesAgentAndData()
        {
            PropertyImage image = new PropertyImage { PublicId = "homehunt/properties/3f9a1c" };
            Property property = new Property { Images = new List<PropertyImage> { image } };
            IdentityUser user = new IdentityUser { Id = UserId };
            Agent agent = new Agent { Id = 8, User = user, Properties = new List<Property> { property } };
            _agents.Setup(a => a.FindWithPropertiesAsync(8, It.IsAny<CancellationToken>())).ReturnsAsync(agent);

            bool deleted = await _service.DeleteAgentAsync(8);

            Assert.True(deleted);
            _properties.Verify(p => p.Remove(agent.Properties), Times.Once);
            _agents.Verify(a => a.Remove(agent), Times.Once);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _images.Verify(i => i.DeleteFromStorageAsync(It.Is<IEnumerable<PropertyImage>>(images => images.Single() == image)), Times.Once);
            _userManager.Verify(m => m.DeleteAsync(user), Times.Once);
        }
    }
}
