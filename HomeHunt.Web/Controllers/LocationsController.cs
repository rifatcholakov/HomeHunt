using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Locations;
using HomeHunt.Service.Data.Locations.Request;
using HomeHunt.Service.Data.Locations.Response;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Mvc;
using HomeHunt.Common;
using static HomeHunt.Common.Messages.Location;

namespace HomeHunt.Controllers
{
    public class LocationsController : Controller
    {
        private readonly ILocationService _locationService;
        private readonly IMapper _mapper;

        public LocationsController(ILocationService locationService, IMapper mapper)
        {
            _locationService = locationService;
            _mapper = mapper;
        }

        public async Task<IActionResult> Index(int page = 1)
        {
            PagedResponseData<GetAllLocationsResponseData> response = await _locationService.GetAllLocationsAsync(page, DisplayConstants.TablePageSize, HttpContext.RequestAborted);

            return View(_mapper.Map<PagedViewModel<LocationListViewModel>>(response));
        }

        public async Task<IActionResult> Details(int id)
        {
            GetLocationDetailsResponseData? location = await _locationService.GetLocationDetailsAsync(id, HttpContext.RequestAborted);

            if (location == null)
            {
                return NotFound();
            }

            return View(_mapper.Map<LocationDetailsViewModel>(location));
        }

        [Authorize(Policy = Policies.CanManageLocations)]
        public IActionResult Create()
        {
            return View(new LocationFormViewModel());
        }

        [Authorize(Policy = Policies.CanManageLocations)]
        [HttpPost]
        public async Task<IActionResult> Create(LocationFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (await _locationService.LocationExistsAsync(model.City, model.Neighborhood, cancellationToken: HttpContext.RequestAborted))
            {
                ModelState.AddModelError(nameof(model.Neighborhood), AlreadyExistsMessage);
                return View(model);
            }

            string? cityOfPostalCode = await _locationService.GetCityByPostalCodeAsync(model.PostalCode, cancellationToken: HttpContext.RequestAborted);

            if (cityOfPostalCode != null && !string.Equals(cityOfPostalCode, model.City, StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(nameof(model.PostalCode), string.Format(PostalCodeBelongsToMessage, cityOfPostalCode));
                return View(model);
            }

            OperationResponseData result = await _locationService.CreateLocationAsync(_mapper.Map<SaveLocationRequestData>(model), HttpContext.RequestAborted);

            if (!result.Succeeded)
            {
                AddErrors(result, nameof(model.Neighborhood));
                return View(model);
            }

            TempData[TempDataKeys.SuccessMessage] = CreatedMessage;
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Policy = Policies.CanManageLocations)]
        public async Task<IActionResult> Delete(int id)
        {
            GetLocationDetailsResponseData? location = await _locationService.GetLocationDetailsAsync(id, HttpContext.RequestAborted);

            if (location == null)
            {
                return NotFound();
            }

            return View(_mapper.Map<LocationDetailsViewModel>(location));
        }

        [Authorize(Policy = Policies.CanManageLocations)]
        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            bool deleted = await _locationService.DeleteLocationAsync(id, HttpContext.RequestAborted);

            if (!deleted)
            {
                return NotFound();
            }

            TempData[TempDataKeys.SuccessMessage] = DeletedMessage;
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Policy = Policies.CanManageLocations)]
        public async Task<IActionResult> Edit(int id)
        {
            GetLocationForEditResponseData? location = await _locationService.GetLocationForEditAsync(id, HttpContext.RequestAborted);

            if (location == null)
            {
                return NotFound();
            }

            return View(_mapper.Map<LocationFormViewModel>(location));
        }

        [Authorize(Policy = Policies.CanManageLocations)]
        [HttpPost]
        public async Task<IActionResult> Edit(int id, LocationFormViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (await _locationService.LocationExistsAsync(model.City, model.Neighborhood, id, cancellationToken: HttpContext.RequestAborted))
            {
                ModelState.AddModelError(nameof(model.Neighborhood), AlreadyExistsMessage);
                return View(model);
            }

            string? cityOfPostalCode = await _locationService.GetCityByPostalCodeAsync(model.PostalCode, id, HttpContext.RequestAborted);

            if (cityOfPostalCode != null && !string.Equals(cityOfPostalCode, model.City, StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(nameof(model.PostalCode), string.Format(PostalCodeBelongsToMessage, cityOfPostalCode));
                return View(model);
            }

            OperationResponseData result = await _locationService.UpdateLocationAsync(id, _mapper.Map<SaveLocationRequestData>(model), HttpContext.RequestAborted);

            if (result.NotFound)
            {
                return NotFound();
            }

            if (!result.Succeeded)
            {
                AddErrors(result, nameof(model.Neighborhood));
                return View(model);
            }

            TempData[TempDataKeys.SuccessMessage] = UpdatedMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        private void AddErrors(OperationResponseData result, string field)
        {
            foreach (string error in result.Errors)
            {
                ModelState.AddModelError(field, error);
            }
        }
    }
}
