using HomeHunt.Common;
using HomeHunt.Data;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data.Properties.Response;
using HomeHunt.Tests.TestSupport;
using Microsoft.AspNetCore.Identity;

namespace HomeHunt.Tests.Repositories
{
    public class FavoriteRepositoryTests
    {
        private const string MissingUserId = "e4a9d7c2-1b83-4a6f-9d05-7c3f8b2a6e91";

        private readonly ApplicationDbContext _context = TestDb.Create();
        private readonly FavoriteRepository _repository;
        private readonly IdentityUser _user;
        private readonly Property _lozenetsFlat;
        private readonly Property _vitoshaHouse;

        public FavoriteRepositoryTests()
        {
            _repository = new FavoriteRepository(_context, TestMapper.Configuration);
            _user = _context.AddUser("ivan.petrov@gmail.com");
            Agent agent = _context.AddAgent("Maria", "Georgieva", "+359888123456", "maria.g@abv.bg");
            Location location = _context.AddLocation("Sofia", "Lozenets", "1164");
            _lozenetsFlat = _context.AddProperty(agent, location, "Two-bedroom apartment in Lozenets");
            _vitoshaHouse = _context.AddProperty(agent, location, "House with garden near Vitosha");
        }

        [Fact]
        public async Task Exists_Find_GetIds()
        {
            _context.AddFavorite(_user.Id, _lozenetsFlat);

            Assert.True(await _repository.ExistsAsync(_user.Id, _lozenetsFlat.Id));
            Assert.False(await _repository.ExistsAsync(_user.Id, _vitoshaHouse.Id));
            Assert.NotNull(await _repository.FindAsync(_user.Id, _lozenetsFlat.Id));
            Assert.Null(await _repository.FindAsync(_user.Id, _vitoshaHouse.Id));
            Assert.Equal(new[] { _lozenetsFlat.Id }, await _repository.GetPropertyIdsAsync(_user.Id));
            Assert.Empty(await _repository.GetPropertyIdsAsync(MissingUserId));
        }

        [Fact]
        public async Task GetProperties_NewestFirst()
        {
            _context.AddFavorite(_user.Id, _lozenetsFlat, new DateTime(2024, 3, 14));
            _context.AddFavorite(_user.Id, _vitoshaHouse, new DateTime(2026, 2, 9));

            List<GetPropertiesResponseData> properties = await _repository.GetPropertiesAsync<GetPropertiesResponseData>(_user.Id);

            Assert.Equal(new[] { "House with garden near Vitosha", "Two-bedroom apartment in Lozenets" }, properties.Select(p => p.Title));
        }

        [Fact]
        public async Task AddAndRemove_Work()
        {
            _repository.Add(new FavoriteProperty { UserId = _user.Id, PropertyId = _lozenetsFlat.Id, CreatedOn = DateTime.Now });
            await _context.SaveChangesAsync();
            Assert.Equal(1, await _repository.CountAsync());

            FavoriteProperty favorite = (await _repository.FindAsync(_user.Id, _lozenetsFlat.Id))!;
            _repository.Remove(favorite);
            await _context.SaveChangesAsync();
            Assert.Equal(0, await _repository.CountAsync());
        }
    }

    public class UserRepositoryTests
    {
        private const string MissingUserId = "0d5f2b8e-93a7-4c61-b4e8-5a1c7d9e3f26";

        private readonly ApplicationDbContext _context = TestDb.Create();
        private readonly UserRepository _repository;

        public UserRepositoryTests()
        {
            _repository = new UserRepository(_context);
        }

        [Fact]
        public async Task Count_AllUsers()
        {
            _context.AddUser("georgi.dimitrov@gmail.com");
            _context.AddUser("elena.stoyanova@abv.bg");

            Assert.Equal(2, await _repository.CountAsync());
        }

        [Fact]
        public async Task GetPaged_OrdersAndSearches()
        {
            _context.AddUser("stefan.nikolov@gmail.com");
            _context.AddUser("maria.georgieva@abv.bg");
            _context.AddUser("maria.petrova@mail.bg");

            PagedResponseData<UserSummary> all = await _repository.GetPagedAsync(null, 1, 10);
            PagedResponseData<UserSummary> searched = await _repository.GetPagedAsync("  maria ", 1, 10);

            Assert.Equal(new[] { "maria.georgieva@abv.bg", "maria.petrova@mail.bg", "stefan.nikolov@gmail.com" }, all.Items.Select(u => u.Email));
            Assert.Equal(new[] { "maria.georgieva@abv.bg", "maria.petrova@mail.bg" }, searched.Items.Select(u => u.Email));
            Assert.Equal(2, searched.TotalCount);
        }

        [Fact]
        public async Task Get_AgentIdAndCount()
        {
            Agent agent = _context.AddAgent("Georgi", "Dimitrov", "+359888123456", "georgi.dimitrov@gmail.com");
            Location location = _context.AddLocation("Burgas", "Sarafovo", "8000");
            _context.AddProperty(agent, location);
            _context.AddProperty(agent, location);
            IdentityUser plain = _context.AddUser("elena.stoyanova@abv.bg");

            UserSummary? agentSummary = await _repository.GetAsync(agent.UserId);
            UserSummary? plainSummary = await _repository.GetAsync(plain.Id);

            Assert.Equal(agent.Id, agentSummary!.AgentId);
            Assert.Equal(2, agentSummary.PropertyCount);
            Assert.Null(plainSummary!.AgentId);
            Assert.Equal(0, plainSummary.PropertyCount);
        }

        [Fact]
        public async Task Get_UnknownUser_ReturnsNull()
        {
            Assert.Null(await _repository.GetAsync(MissingUserId));
        }

        [Fact]
        public async Task GetRoleNames_PerUser()
        {
            IdentityUser admin = _context.AddUser("ivan.petrov@gmail.com");
            IdentityUser agent = _context.AddUser("maria.g@abv.bg");
            IdentityUser regular = _context.AddUser("nikolay.kolev@mail.bg");
            string agentRoleId = Guid.NewGuid().ToString();
            string adminRoleId = Guid.NewGuid().ToString();
            _context.Roles.Add(new IdentityRole { Id = agentRoleId, Name = Roles.Agent });
            _context.Roles.Add(new IdentityRole { Id = adminRoleId, Name = Roles.Administrator });
            _context.UserRoles.Add(new IdentityUserRole<string> { UserId = admin.Id, RoleId = agentRoleId });
            _context.UserRoles.Add(new IdentityUserRole<string> { UserId = admin.Id, RoleId = adminRoleId });
            _context.UserRoles.Add(new IdentityUserRole<string> { UserId = agent.Id, RoleId = agentRoleId });
            _context.SaveChanges();

            Dictionary<string, List<string>> roles = await _repository.GetRoleNamesAsync(new[] { admin.Id, agent.Id, regular.Id });

            Assert.Equal(new[] { Roles.Administrator, Roles.Agent }, roles[admin.Id]);
            Assert.Equal(new[] { Roles.Agent }, roles[agent.Id]);
            Assert.False(roles.ContainsKey(regular.Id));
        }
    }
}
