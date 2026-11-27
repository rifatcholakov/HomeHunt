using AutoMapper;
using HomeHunt.Service.Data.Locations.Request;
using HomeHunt.Service.Data.Locations.Response;
using HomeHunt.ViewModels;

namespace HomeHunt.Mapping
{
    public class LocationViewModelProfile : Profile
    {
        public LocationViewModelProfile()
        {
            CreateMap<GetAllLocationsResponseData, LocationListViewModel>();

            CreateMap<GetLocationDetailsResponseData, LocationDetailsViewModel>();

            CreateMap<GetLocationForEditResponseData, LocationFormViewModel>();

            CreateMap<GetCityCountsResponseData, CityCountViewModel>();

            CreateMap<LocationFormViewModel, SaveLocationRequestData>();
        }
    }
}
