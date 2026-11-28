using AutoMapper;
using HomeHunt.Service.Data.Dashboard;
using HomeHunt.Service.Data.Dashboard.Response;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace HomeHunt.Areas.Admin.Controllers
{
    public class DashboardController : AdminControllerBase
    {
        private readonly IDashboardService _dashboardService;
        private readonly IMapper _mapper;

        public DashboardController(IDashboardService dashboardService, IMapper mapper)
        {
            _dashboardService = dashboardService;
            _mapper = mapper;
        }

        public async Task<IActionResult> Index()
        {
            GetDashboardResponseData response = await _dashboardService.GetDashboardAsync(HttpContext.RequestAborted);

            return View(_mapper.Map<DashboardViewModel>(response));
        }
    }
}
