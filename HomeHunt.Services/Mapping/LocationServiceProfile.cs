using AutoMapper;
using HomeHunt.Common;
using HomeHunt.Common.Enums;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data.Locations.Request;
using HomeHunt.Service.Data.Locations.Response;

namespace HomeHunt.Services.Mapping
{
    public class LocationServiceProfile : Profile
    {
        public LocationServiceProfile()
        {
            CreateMap<Location, GetAllLocationsResponseData>()
                .ForMember(d => d.PropertyCount, o => o.MapFrom(s => s.Properties.Count));

            CreateMap<Location, GetLocationDetailsResponseData>()
                .ForMember(d => d.PropertyCount, o => o.MapFrom(s => s.Properties.Count))
                .ForMember(d => d.ForSaleCount, o => o.MapFrom(s => s.Properties
                    .Count(p => p.Status == PropertyStatus.Available && p.ListingType == ListingType.Sale)))
                .ForMember(d => d.ForRentCount, o => o.MapFrom(s => s.Properties
                    .Count(p => p.Status == PropertyStatus.Available && p.ListingType == ListingType.Rent)))
                .ForMember(d => d.Properties, o => o.MapFrom(s => s.Properties.OrderByDescending(p => p.CreatedOn)));

            CreateMap<Location, GetLocationOptionsResponseData>()
                .ForMember(d => d.Text, o => o.MapFrom(s => s.City + ", " + s.Neighborhood));

            CreateMap<Location, GetLocationForEditResponseData>();

            CreateMap<CityPropertyCount, GetCityCountsResponseData>();

            CreateMap<SaveLocationRequestData, Location>()
                .ForMember(d => d.City, o => o.MapFrom(s => Helpers.CapitalizeFirstLetter(s.City)))
                .ForMember(d => d.Neighborhood, o => o.MapFrom(s => Helpers.CapitalizeFirstLetter(s.Neighborhood)))
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.Properties, o => o.Ignore());
        }
    }
}
