using AutoMapper;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data.Dashboard.Response;

namespace HomeHunt.Services.Mapping
{
    public class DashboardServiceProfile : Profile
    {
        public DashboardServiceProfile()
        {
            CreateMap<Property, GetDashboardPropertyResponseData>()
                .ForMember(d => d.City, o => o.MapFrom(s => s.Location.City));

            CreateMap<Agent, GetDashboardAgentResponseData>()
                .ForMember(d => d.PropertyCount, o => o.MapFrom(s => s.Properties.Count));

            CreateMap<PropertyStatusCount, GetStatusCountResponseData>();
        }
    }
}
