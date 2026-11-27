using AutoMapper;
using HomeHunt.Service.Data.Locations;
using HomeHunt.Service.Data.Locations.Response;
using HomeHunt.Service.Data.Properties;
using HomeHunt.Service.Data.Properties.Response;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace HomeHunt.Controllers
{
    public class HomeController : Controller
    {
        private const int RecentPropertiesCount = 3;

        private readonly IPropertyService _propertyService;
        private readonly ILocationService _locationService;
        private readonly IMapper _mapper;

        public HomeController(IPropertyService propertyService, ILocationService locationService, IMapper mapper)
        {
            _propertyService = propertyService;
            _locationService = locationService;
            _mapper = mapper;
        }

        public async Task<IActionResult> Index()
        {
            IEnumerable<GetPropertiesResponseData> recentProperties = await _propertyService.GetRecentPropertiesAsync(RecentPropertiesCount);
            IEnumerable<string> cities = await _locationService.GetCitiesAsync();
            IEnumerable<GetCityCountsResponseData> cityCounts = await _locationService.GetCityCountsAsync();

            HomeViewModel model = new HomeViewModel
            {
                AvailableCount = await _propertyService.CountAvailablePropertiesAsync(),
                ForSaleCount = await _propertyService.CountAvailablePropertiesForSaleAsync(),
                ForRentCount = await _propertyService.CountAvailablePropertiesForRentAsync(),
                RecentProperties = _mapper.Map<List<PropertyListViewModel>>(recentProperties),
                Cities = cities.ToList(),
                CityCounts = _mapper.Map<List<CityCountViewModel>>(cityCounts)
            };

            return View(model);
        }

        public IActionResult About()
        {
            return View();
        }
    }
}
