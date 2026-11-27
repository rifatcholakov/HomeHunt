using AutoMapper;
using HomeHunt.Service.Data.Agents.Response;
using HomeHunt.Service.Data.Images.Request;
using HomeHunt.Service.Data.Locations.Response;
using HomeHunt.Service.Data.Properties.Request;
using HomeHunt.Service.Data.Properties.Response;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HomeHunt.Mapping
{
    public class PropertyViewModelProfile : Profile
    {
        public PropertyViewModelProfile()
        {
            CreateMap<GetPropertiesResponseData, PropertyListViewModel>();

            CreateMap<GetPropertyImageResponseData, PropertyImageViewModel>();

            CreateMap<GetPropertyDetailsResponseData, PropertyDetailsViewModel>();

            CreateMap<GetPropertyForEditResponseData, PropertyFormViewModel>()
                .ForMember(d => d.NewImages, o => o.Ignore())
                .ForMember(d => d.ImageOrder, o => o.Ignore())
                .ForMember(d => d.RemoveImageIds, o => o.Ignore())
                .ForMember(d => d.Locations, o => o.Ignore())
                .ForMember(d => d.Agents, o => o.Ignore())
                .ForMember(d => d.CanChooseAgent, o => o.Ignore());

            CreateMap<GetLocationOptionsResponseData, SelectListItem>()
                .ForMember(d => d.Value, o => o.MapFrom(s => s.Id.ToString()))
                .ForMember(d => d.Group, o => o.Ignore())
                .ForMember(d => d.Selected, o => o.Ignore())
                .ForMember(d => d.Disabled, o => o.Ignore());

            CreateMap<GetAgentOptionsResponseData, SelectListItem>()
                .ForMember(d => d.Value, o => o.MapFrom(s => s.Id.ToString()))
                .ForMember(d => d.Group, o => o.Ignore())
                .ForMember(d => d.Selected, o => o.Ignore())
                .ForMember(d => d.Disabled, o => o.Ignore());

            CreateMap<IFormFile, ImageUploadRequestData>()
                .ForMember(d => d.Content, o => o.MapFrom(s => s.OpenReadStream()));

            CreateMap<List<string>, List<ImageOrderRequestData>>()
                .ConvertUsing<ImageOrderConverter>();

            CreateMap<PropertyFormViewModel, SavePropertyRequestData>()
                .Include<PropertyFormViewModel, UpdatePropertyRequestData>();

            CreateMap<PropertyFormViewModel, UpdatePropertyRequestData>();

            CreateMap<PropertySearchViewModel, SearchPropertiesRequestData>()
                .ForMember(d => d.PageSize, o => o.Ignore());
        }
    }
}
