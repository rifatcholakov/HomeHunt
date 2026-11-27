using AutoMapper;
using HomeHunt.Common.Enums;
using HomeHunt.Service.Data.Dashboard.Response;
using HomeHunt.ViewModels;

namespace HomeHunt.Mapping
{
    public class DashboardViewModelProfile : Profile
    {
        public DashboardViewModelProfile()
        {
            CreateMap<GetDashboardPropertyResponseData, DashboardPropertyViewModel>();

            CreateMap<GetDashboardAgentResponseData, DashboardAgentViewModel>()
                .ForMember(d => d.FullName, o => o.MapFrom(s => s.FirstName + " " + s.LastName));

            CreateMap<GetDashboardResponseData, DashboardViewModel>()
                .ForMember(d => d.StatusCounts, o => o.MapFrom(s => Enum.GetValues<PropertyStatus>()
                    .Select(status => new StatusCountViewModel
                    {
                        Status = status,
                        Count = s.StatusCounts.Where(c => c.Status == status).Select(c => c.Count).FirstOrDefault()
                    })
                    .ToList()));
        }
    }
}
