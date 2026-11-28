using System.Security.Claims;
using AutoMapper;
using HomeHunt.Service.Data.Favorites;
using HomeHunt.Service.Data.Properties.Response;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeHunt.Controllers
{
    [Authorize]
    public class FavoritesController : Controller
    {
        private readonly IFavoriteService _favoriteService;
        private readonly IMapper _mapper;

        public FavoritesController(IFavoriteService favoriteService, IMapper mapper)
        {
            _favoriteService = favoriteService;
            _mapper = mapper;
        }

        public async Task<IActionResult> Index()
        {
            IEnumerable<GetPropertiesResponseData> response = await _favoriteService.GetFavoritePropertiesAsync(GetUserId(), HttpContext.RequestAborted);

            return View(_mapper.Map<List<PropertyListViewModel>>(response));
        }

        [HttpPost]
        public async Task<IActionResult> Add(int propertyId, string? returnUrl)
        {
            bool added = await _favoriteService.AddFavoriteAsync(GetUserId(), propertyId, HttpContext.RequestAborted);

            if (!added)
            {
                return NotFound();
            }

            return RedirectBack(returnUrl);
        }

        [HttpPost]
        public async Task<IActionResult> Remove(int propertyId, string? returnUrl)
        {
            await _favoriteService.RemoveFavoriteAsync(GetUserId(), propertyId, HttpContext.RequestAborted);

            return RedirectBack(returnUrl);
        }

        private string GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        }

        private IActionResult RedirectBack(string? returnUrl)
        {
            if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            {
                return NoContent();
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
