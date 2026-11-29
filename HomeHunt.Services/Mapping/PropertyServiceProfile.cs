using AutoMapper;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data.Properties.Request;
using HomeHunt.Service.Data.Properties.Response;

namespace HomeHunt.Services.Mapping
{
    public class PropertyServiceProfile : Profile
    {
        public PropertyServiceProfile()
        {
            CreateMap<PropertyImage, GetPropertyImageResponseData>();

            CreateMap<Property, GetPropertiesResponseData>()
                .ForMember(d => d.City, o => o.MapFrom(s => s.Location.City))
                .ForMember(d => d.Neighborhood, o => o.MapFrom(s => s.Location.Neighborhood))
                .ForMember(d => d.ImageUrl, o => o.MapFrom(s => s.Images
                    .OrderBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => i.Url)
                    .FirstOrDefault()))
                .ForMember(d => d.OwnerUserId, o => o.MapFrom(s => s.Agent.UserId));

            CreateMap<Property, GetPropertyForEditResponseData>()
                .ForMember(d => d.Images, o => o.MapFrom(s => s.Images
                    .OrderBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)));

            CreateMap<Property, GetPropertyDetailsResponseData>()
                .ForMember(d => d.City, o => o.MapFrom(s => s.Location.City))
                .ForMember(d => d.Neighborhood, o => o.MapFrom(s => s.Location.Neighborhood))
                .ForMember(d => d.OwnerUserId, o => o.MapFrom(s => s.Agent.UserId))
                .ForMember(d => d.AgentEmail, o => o.MapFrom(s => s.Agent.User.Email!))
                .ForMember(d => d.Images, o => o.MapFrom(s => s.Images
                    .OrderBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)));

            CreateMap<SearchPropertiesRequestData, PropertySearchCriteria>();

            CreateMap<SavePropertyRequestData, Property>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.CreatedOn, o => o.Ignore())
                .ForMember(d => d.Location, o => o.Ignore())
                .ForMember(d => d.Agent, o => o.Ignore())
                .ForMember(d => d.Images, o => o.Ignore());
        }
    }
}
