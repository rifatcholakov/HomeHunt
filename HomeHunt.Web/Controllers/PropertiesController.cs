using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using HomeHunt.Validation;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Agents;
using HomeHunt.Service.Data.Agents.Response;
using HomeHunt.Service.Data.Locations;
using HomeHunt.Service.Data.Locations.Response;
using HomeHunt.Service.Data.Properties;
using HomeHunt.Service.Data.Properties.Request;
using HomeHunt.Service.Data.Properties.Response;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using HomeHunt.Common;
using static HomeHunt.Common.Messages.Property;

namespace HomeHunt.Controllers
{
    public class PropertiesController : Controller
    {
        private readonly IPropertyService _propertyService;
        private readonly ILocationService _locationService;
        private readonly IAgentService _agentService;
        private readonly IAuthorizationService _authorizationService;
        private readonly IMapper _mapper;

        public PropertiesController(
            IPropertyService propertyService,
            ILocationService locationService,
            IAgentService agentService,
            IAuthorizationService authorizationService,
            IMapper mapper)
        {
            _propertyService = propertyService;
            _locationService = locationService;
            _agentService = agentService;
            _authorizationService = authorizationService;
            _mapper = mapper;
        }

        public async Task<IActionResult> Index(PropertySearchViewModel searchModel)
        {
            if (searchModel.MinPrice != null && searchModel.MaxPrice != null && searchModel.MinPrice > searchModel.MaxPrice)
            {
                ModelState.AddModelError(nameof(searchModel.MinPrice), MinPriceGreaterThanMaxMessage);
            }

            IEnumerable<string> cities = await _locationService.GetCitiesAsync(HttpContext.RequestAborted);
            searchModel.Cities = cities.ToList();

            if (ModelState.IsValid)
            {
                PagedResponseData<GetPropertiesResponseData> response = await _propertyService
                    .SearchPropertiesAsync(_mapper.Map<SearchPropertiesRequestData>(searchModel));

                searchModel.Page = response.Page;
                searchModel.TotalPages = response.TotalPages;
                searchModel.TotalCount = response.TotalCount;

                searchModel.Properties = _mapper.Map<List<PropertyListViewModel>>(response.Items);
            }

            return View(searchModel);
        }

        public async Task<IActionResult> Details(int id)
        {
            GetPropertyDetailsResponseData? property = await _propertyService.GetPropertyDetailsAsync(id, HttpContext.RequestAborted);

            if (property == null)
            {
                return NotFound();
            }

            return View(_mapper.Map<PropertyDetailsViewModel>(property));
        }

        [Authorize]
        public async Task<IActionResult> GetStartedListing()
        {
            AuthorizationResult result = await _authorizationService.AuthorizeAsync(User, Policies.CanManageProperties);

            if (result.Succeeded)
            {
                return RedirectToAction(nameof(Create));
            }

            return RedirectToPage(Routes.UpgradeToAgentPage, new { area = Routes.IdentityArea });
        }

        [Authorize(Policy = Policies.CanManageProperties)]
        public async Task<IActionResult> Create()
        {
            PropertyFormViewModel model = new PropertyFormViewModel();

            if (!await AssignOwnAgentAsync(model))
            {
                return Forbid();
            }

            await PopulateLocationAndAgentOptionsAsync(model);

            return View(model);
        }

        [Authorize(Policy = Policies.CanManageProperties)]
        [HttpPost]
        public async Task<IActionResult> Create(PropertyFormViewModel model)
        {
            if (!await AssignOwnAgentAsync(model))
            {
                return Forbid();
            }

            await ValidateFormAsync(model);

            if (!ModelState.IsValid)
            {
                await PopulateLocationAndAgentOptionsAsync(model);
                return View(model);
            }

            OperationResponseData result = await _propertyService.CreatePropertyAsync(_mapper.Map<SavePropertyRequestData>(model), HttpContext.RequestAborted);

            if (!result.Succeeded)
            {
                AddErrors(result);
                await PopulateLocationAndAgentOptionsAsync(model);
                return View(model);
            }

            TempData[TempDataKeys.SuccessMessage] = CreatedMessage;
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Policy = Policies.CanManageProperties)]
        public async Task<IActionResult> Edit(int id)
        {
            IActionResult? denied = await CheckCanModifyAsync(id);

            if (denied != null)
            {
                return denied;
            }

            GetPropertyForEditResponseData? property = await _propertyService.GetPropertyForEditAsync(id, HttpContext.RequestAborted);

            if (property == null)
            {
                return NotFound();
            }

            PropertyFormViewModel model = _mapper.Map<PropertyFormViewModel>(property);

            await PopulateLocationAndAgentOptionsAsync(model);

            return View(model);
        }

        [Authorize(Policy = Policies.CanManageProperties)]
        [HttpPost]
        public async Task<IActionResult> Edit(int id, PropertyFormViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            IActionResult? denied = await CheckCanModifyAsync(id);

            if (denied != null)
            {
                return denied;
            }

            if (!await AssignOwnAgentAsync(model))
            {
                return Forbid();
            }

            await ValidateFormAsync(model);

            if (!ModelState.IsValid)
            {
                await PopulateLocationAndAgentOptionsAsync(model);
                await LoadExistingImagesAsync(model);
                return View(model);
            }

            OperationResponseData result = await _propertyService.UpdatePropertyAsync(id, _mapper.Map<UpdatePropertyRequestData>(model), HttpContext.RequestAborted);

            if (result.NotFound)
            {
                return NotFound();
            }

            if (!result.Succeeded)
            {
                AddErrors(result);
                await PopulateLocationAndAgentOptionsAsync(model);
                await LoadExistingImagesAsync(model);
                return View(model);
            }

            TempData[TempDataKeys.SuccessMessage] = UpdatedMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize(Policy = Policies.CanManageProperties)]
        public async Task<IActionResult> Delete(int id)
        {
            IActionResult? denied = await CheckCanModifyAsync(id);

            if (denied != null)
            {
                return denied;
            }

            GetPropertyDetailsResponseData? property = await _propertyService.GetPropertyDetailsAsync(id, HttpContext.RequestAborted);

            if (property == null)
            {
                return NotFound();
            }

            return View(_mapper.Map<PropertyDetailsViewModel>(property));
        }

        [Authorize(Policy = Policies.CanManageProperties)]
        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            IActionResult? denied = await CheckCanModifyAsync(id);

            if (denied != null)
            {
                return denied;
            }

            bool deleted = await _propertyService.DeletePropertyAsync(id, HttpContext.RequestAborted);

            if (!deleted)
            {
                return NotFound();
            }

            TempData[TempDataKeys.SuccessMessage] = DeletedMessage;
            return RedirectToAction(nameof(Index));
        }

        private async Task ValidateFormAsync(PropertyFormViewModel model)
        {
            if (model.LocationId != null && !await _locationService.LocationExistsAsync(model.LocationId.Value, HttpContext.RequestAborted))
            {
                ModelState.AddModelError(nameof(model.LocationId), LocationInvalidMessage);
            }

            if (model.AgentId != null && !await _agentService.AgentExistsAsync(model.AgentId.Value, HttpContext.RequestAborted))
            {
                ModelState.AddModelError(nameof(model.AgentId), AgentInvalidMessage);
            }

            foreach (string error in await ImageFileValidator.ValidateAsync(model.NewImages, HttpContext.RequestAborted))
            {
                ModelState.AddModelError(nameof(model.NewImages), error);
            }
        }

        private void AddErrors(OperationResponseData result)
        {
            foreach (string error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }
        }

        private async Task LoadExistingImagesAsync(PropertyFormViewModel model)
        {
            GetPropertyForEditResponseData? property = await _propertyService.GetPropertyForEditAsync(model.Id, HttpContext.RequestAborted);

            model.Images = _mapper.Map<List<PropertyImageViewModel>>(property?.Images ?? new List<GetPropertyImageResponseData>());
        }

        private async Task<IActionResult?> CheckCanModifyAsync(int propertyId)
        {
            string? ownerUserId = await _propertyService.GetOwnerUserIdAsync(propertyId, HttpContext.RequestAborted);

            if (ownerUserId == null)
            {
                return NotFound();
            }

            AuthorizationResult result = await _authorizationService.AuthorizeAsync(User, ownerUserId, Policies.CanModifyProperty);

            return result.Succeeded ? null : Forbid();
        }

        private async Task<bool> AssignOwnAgentAsync(PropertyFormViewModel model)
        {
            if (User.IsInRole(Roles.Administrator))
            {
                return true;
            }

            int? ownAgentId = await _agentService.GetAgentIdByUserIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!, HttpContext.RequestAborted);

            if (ownAgentId == null)
            {
                return false;
            }

            model.AgentId = ownAgentId;
            ModelState.Remove(nameof(model.AgentId));

            return true;
        }

        private async Task PopulateLocationAndAgentOptionsAsync(PropertyFormViewModel model)
        {
            model.CanChooseAgent = User.IsInRole(Roles.Administrator);

            IEnumerable<GetLocationOptionsResponseData> locations = await _locationService.GetLocationOptionsAsync(HttpContext.RequestAborted);
            IEnumerable<GetAgentOptionsResponseData> agents = model.CanChooseAgent
                ? await _agentService.GetAgentOptionsAsync(HttpContext.RequestAborted)
                : Enumerable.Empty<GetAgentOptionsResponseData>();

            model.Locations = _mapper.Map<List<SelectListItem>>(locations);
            model.Agents = _mapper.Map<List<SelectListItem>>(agents);
        }
    }
}
