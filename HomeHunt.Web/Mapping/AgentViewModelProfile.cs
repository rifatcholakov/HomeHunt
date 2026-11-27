using AutoMapper;
using HomeHunt.Service.Data.Agents.Request;
using HomeHunt.Service.Data.Agents.Response;
using HomeHunt.ViewModels;

namespace HomeHunt.Mapping
{
    public class AgentViewModelProfile : Profile
    {
        public AgentViewModelProfile()
        {
            CreateMap<GetAllAgentsResponseData, AgentListViewModel>();

            CreateMap<GetAgentDetailsResponseData, AgentDetailsViewModel>();

            CreateMap<GetAgentForEditResponseData, AgentFormViewModel>();

            CreateMap<AgentFormViewModel, AgentProfileRequestData>();

            CreateMap<AgentCreateViewModel, CreateAgentRequestData>();

            CreateMap<AgentUpgradeViewModel, UpgradeToAgentRequestData>()
                .ForMember(d => d.UserId, o => o.Ignore());
        }
    }
}
