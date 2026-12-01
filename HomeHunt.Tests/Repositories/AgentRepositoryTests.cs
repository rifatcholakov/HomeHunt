using HomeHunt.Common;
using HomeHunt.Common.Enums;
using HomeHunt.Data;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories;
using HomeHunt.Service.Data.Agents.Response;
using HomeHunt.Service.Data.Dashboard.Response;
using HomeHunt.Tests.TestSupport;

namespace HomeHunt.Tests.Repositories
{
    public class AgentRepositoryTests
    {
        private const string MissingUserId = "b7e1c3a0-6d42-4f19-8a55-0c9d2e7f3b14";

        private readonly ApplicationDbContext _context = TestDb.Create();
        private readonly AgentRepository _repository;

        public AgentRepositoryTests()
        {
            _repository = new AgentRepository(_context, TestMapper.Configuration);
        }

        [Fact]
        public async Task GetPaged_OrdersByName()
        {
            _context.AddAgent("Stefan", "Todorov", "+359888410203", "stefan.todorov@gmail.com");
            _context.AddAgent("Elena", "Todorov", "+359887552911", "elena.t@abv.bg");
            _context.AddAgent("Maria", "Angelova", "+359899174620", "maria.angelova@mail.bg");

            PagedResponseData<GetAllAgentsResponseData> first = await _repository.GetPagedAsync<GetAllAgentsResponseData>(1, 2);
            PagedResponseData<GetAllAgentsResponseData> second = await _repository.GetPagedAsync<GetAllAgentsResponseData>(2, 2);

            Assert.Equal(new[] { "Elena", "Maria" }, first.Items.Select(a => a.FirstName));
            Assert.Equal("Stefan", Assert.Single(second.Items).FirstName);
            Assert.Equal(3, first.TotalCount);
            Assert.Equal(2, first.TotalPages);
        }

        [Fact]
        public async Task Get_MapsEmailAndCounts()
        {
            Agent agent = _context.AddAgent("Maria", "Georgieva", "+359888123456", "maria.g@abv.bg", "Imoti Plus");
            Location location = _context.AddLocation("Sofia", "Lozenets", "1164");
            _context.AddProperty(agent, location, listing: ListingType.Sale, status: PropertyStatus.Available);
            _context.AddProperty(agent, location, listing: ListingType.Rent, status: PropertyStatus.Available);
            _context.AddProperty(agent, location, listing: ListingType.Sale, status: PropertyStatus.Sold);

            GetAgentDetailsResponseData? details = await _repository.GetAsync<GetAgentDetailsResponseData>(agent.Id);

            Assert.NotNull(details);
            Assert.Equal("maria.g@abv.bg", details.Email);
            Assert.Equal("Imoti Plus", details.AgencyName);
            Assert.Equal(3, details.PropertyCount);
            Assert.Equal(1, details.ForSaleCount);
            Assert.Equal(1, details.ForRentCount);
            Assert.Equal(3, details.Properties.Count);
        }

        [Fact]
        public async Task Get_UnknownId_ReturnsNull()
        {
            Assert.Null(await _repository.GetAsync<GetAgentDetailsResponseData>(999));
        }

        [Fact]
        public async Task GetAll_OrderedByName()
        {
            _context.AddAgent("Stefan", "Todorov", "+359888410203", "stefan.todorov@gmail.com");
            _context.AddAgent("Maria", "Angelova", "+359899174620", "maria.angelova@mail.bg");

            List<GetAgentOptionsResponseData> options = await _repository.GetAllAsync<GetAgentOptionsResponseData>();

            Assert.Equal(new[] { "Maria Angelova", "Stefan Todorov" }, options.Select(o => o.Text));
        }

        [Fact]
        public async Task GetTop_OrdersByCount()
        {
            Location location = _context.AddLocation("Plovdiv", "Kapana", "4000");
            Agent busy = _context.AddAgent("Georgi", "Dimitrov", "+359888123456", "georgi.dimitrov@gmail.com");
            Agent calm = _context.AddAgent("Elena", "Stoyanova", "+359877654321", "elena.stoyanova@abv.bg");
            Agent idle = _context.AddAgent("Aleksandar", "Kolev", "+359896330147", "a.kolev@gmail.com");
            _context.AddProperty(busy, location);
            _context.AddProperty(busy, location);
            _context.AddProperty(calm, location);

            List<GetDashboardAgentResponseData> top = await _repository.GetTopAsync<GetDashboardAgentResponseData>(2);

            Assert.Equal(new[] { "Georgi", "Elena" }, top.Select(a => a.FirstName));
            Assert.Equal(2, top[0].PropertyCount);
            Assert.DoesNotContain(top, a => a.Id == idle.Id);
        }

        [Fact]
        public async Task Find_ByUserId_WithProperties()
        {
            Agent agent = _context.AddAgent("Ivan", "Petrov", "+359888123456", "ivan.petrov@gmail.com");
            Location location = _context.AddLocation("Varna", "Sea Garden", "9000");
            Property property = _context.AddProperty(agent, location, "Sea view apartment near the Sea Garden");
            _context.AddImage(property);
            _context.ChangeTracker.Clear();

            Agent? byId = await _repository.FindAsync(agent.Id);
            Agent? byUser = await _repository.FindByUserIdAsync(agent.UserId);
            Agent? withProperties = await _repository.FindWithPropertiesAsync(agent.Id);

            Assert.Equal(agent.Id, byId!.Id);
            Assert.Equal(agent.Id, byUser!.Id);
            Assert.NotNull(withProperties!.User);
            Assert.Single(withProperties.Properties);
            Assert.Single(withProperties.Properties.First().Images);
        }

        [Fact]
        public async Task Find_UnknownValues_ReturnNull()
        {
            Assert.Null(await _repository.FindAsync(999));
            Assert.Null(await _repository.FindByUserIdAsync(MissingUserId));
            Assert.Null(await _repository.FindWithPropertiesAsync(999));
        }

        [Fact]
        public async Task GetIdByUserId_KnownAndUnknown()
        {
            Agent agent = _context.AddAgent("Georgi", "Dimitrov", "+359888123456", "georgi.dimitrov@gmail.com");

            Assert.Equal(agent.Id, await _repository.GetIdByUserIdAsync(agent.UserId));
            Assert.Null(await _repository.GetIdByUserIdAsync(MissingUserId));
        }

        [Fact]
        public async Task Exists_ByIdAndByUser()
        {
            Agent agent = _context.AddAgent("Elena", "Stoyanova", "+359877654321", "elena.stoyanova@abv.bg");

            Assert.True(await _repository.ExistsAsync(agent.Id));
            Assert.False(await _repository.ExistsAsync(999));
            Assert.True(await _repository.ExistsForUserAsync(agent.UserId));
            Assert.False(await _repository.ExistsForUserAsync(MissingUserId));
        }

        [Fact]
        public async Task PhoneExists_IgnoresSelf()
        {
            Agent agent = _context.AddAgent(phone: "+359888123456");

            Assert.True(await _repository.PhoneExistsAsync("+359888123456", 0));
            Assert.False(await _repository.PhoneExistsAsync("+359888123456", agent.Id));
            Assert.False(await _repository.PhoneExistsAsync("+359899745210", 0));
        }
    }
}
