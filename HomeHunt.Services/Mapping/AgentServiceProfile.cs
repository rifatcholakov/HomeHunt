using AutoMapper;
using HomeHunt.Common;
using HomeHunt.Common.Enums;
using HomeHunt.Data.Models;
using HomeHunt.Service.Data.Agents.Request;
using HomeHunt.Service.Data.Agents.Response;

namespace HomeHunt.Services.Mapping
{
    public class AgentServiceProfile : Profile
    {
        public AgentServiceProfile()
        {
            CreateMap<Agent, GetAllAgentsResponseData>()
                .ForMember(d => d.Email, o => o.MapFrom(s => s.User.Email!))
                .ForMember(d => d.PropertyCount, o => o.MapFrom(s => s.Properties.Count));

            CreateMap<Agent, GetAgentDetailsResponseData>()
                .ForMember(d => d.Email, o => o.MapFrom(s => s.User.Email!))
                .ForMember(d => d.PropertyCount, o => o.MapFrom(s => s.Properties.Count))
                .ForMember(d => d.ForSaleCount, o => o.MapFrom(s => s.Properties
                    .Count(p => p.Status == PropertyStatus.Available && p.ListingType == ListingType.Sale)))
                .ForMember(d => d.ForRentCount, o => o.MapFrom(s => s.Properties
                    .Count(p => p.Status == PropertyStatus.Available && p.ListingType == ListingType.Rent)))
                .ForMember(d => d.Properties, o => o.MapFrom(s => s.Properties.OrderByDescending(p => p.CreatedOn)));

            CreateMap<Agent, GetAgentOptionsResponseData>()
                .ForMember(d => d.Text, o => o.MapFrom(s => s.FirstName + " " + s.LastName));

            CreateMap<Agent, GetAgentForEditResponseData>()
                .ForMember(d => d.Email, o => o.MapFrom(s => s.User.Email!));

            CreateMap<AgentProfileRequestData, Agent>()
                .ForMember(d => d.FirstName, o => o.MapFrom(s => Helpers.CapitalizeFirstLetter(s.FirstName)))
                .ForMember(d => d.LastName, o => o.MapFrom(s => Helpers.CapitalizeFirstLetter(s.LastName)))
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.UserId, o => o.Ignore())
                .ForMember(d => d.User, o => o.Ignore())
                .ForMember(d => d.Properties, o => o.Ignore());
        }
    }
}
