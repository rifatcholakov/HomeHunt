using AutoMapper;
using HomeHunt.Common.Enums;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data.Dashboard;
using HomeHunt.Service.Data.Dashboard.Response;

namespace HomeHunt.Services
{
    public class DashboardService : IDashboardService
    {
        private const int RecentPropertiesCount = 5;
        private const int TopAgentsCount = 5;

        private readonly IPropertyRepository _properties;
        private readonly IAgentRepository _agents;
        private readonly ILocationRepository _locations;
        private readonly IUserRepository _users;
        private readonly IFavoriteRepository _favorites;
        private readonly IMapper _mapper;

        public DashboardService(
            IPropertyRepository properties,
            IAgentRepository agents,
            ILocationRepository locations,
            IUserRepository users,
            IFavoriteRepository favorites,
            IMapper mapper)
        {
            _properties = properties;
            _agents = agents;
            _locations = locations;
            _users = users;
            _favorites = favorites;
            _mapper = mapper;
        }

        public async Task<GetDashboardResponseData> GetDashboardAsync(CancellationToken cancellationToken = default)
        {
            return new GetDashboardResponseData
            {
                PropertyCount = await _properties.CountAsync(cancellationToken),
                AvailablePropertyCount = await _properties.CountAsync(PropertyStatus.Available, null, cancellationToken),
                AgentCount = await _agents.CountAsync(cancellationToken),
                LocationCount = await _locations.CountAsync(cancellationToken),
                UserCount = await _users.CountAsync(cancellationToken),
                FavoriteCount = await _favorites.CountAsync(cancellationToken),
                ForSaleCount = await _properties.CountAsync(null, ListingType.Sale, cancellationToken),
                ForRentCount = await _properties.CountAsync(null, ListingType.Rent, cancellationToken),
                StatusCounts = _mapper.Map<List<GetStatusCountResponseData>>(await _properties.GetStatusCountsAsync(cancellationToken)),
                RecentProperties = await _properties.GetRecentAsync<GetDashboardPropertyResponseData>(RecentPropertiesCount, cancellationToken),
                TopAgents = await _agents.GetTopAsync<GetDashboardAgentResponseData>(TopAgentsCount, cancellationToken)
            };
        }
    }
}
