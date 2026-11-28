using System.Security.Claims;
using AutoMapper;
using HomeHunt.Common;
using HomeHunt.Mapping;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Agents;
using HomeHunt.Service.Data.Users;
using HomeHunt.Service.Data.Users.Request;
using HomeHunt.Service.Data.Users.Response;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Mvc;
using static HomeHunt.Common.Messages.Admin;
using static HomeHunt.Common.Messages.Agent;

namespace HomeHunt.Areas.Admin.Controllers
{
    public class UsersController : AdminControllerBase
    {
        private readonly IUserService _userService;
        private readonly IAgentService _agentService;
        private readonly IMapper _mapper;

        public UsersController(IUserService userService, IAgentService agentService, IMapper mapper)
        {
            _userService = userService;
            _agentService = agentService;
            _mapper = mapper;
        }

        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            PagedResponseData<GetUserResponseData> response = await _userService.GetUsersAsync(search, page, DisplayConstants.TablePageSize, HttpContext.RequestAborted);

            UserIndexViewModel model = _mapper.Map<UserIndexViewModel>(response, options => options.Items[MappingItemKeys.CurrentUserId] = CurrentUserId);
            model.Search = search;

            return View(model);
        }

        public async Task<IActionResult> ChangeRole(string id)
        {
            if (IsCurrentUser(id))
            {
                return RedirectWithError(CannotChangeOwnAccountMessage);
            }

            GetUserResponseData? user = await _userService.GetUserAsync(id, HttpContext.RequestAborted);

            if (user == null)
            {
                return NotFound();
            }

            return View(_mapper.Map<ChangeRoleViewModel>(user));
        }

        [HttpPost]
        public async Task<IActionResult> ChangeRole(string id, ChangeRoleInputModel input)
        {
            if (IsCurrentUser(id))
            {
                return RedirectWithError(CannotChangeOwnAccountMessage);
            }

            GetUserResponseData? user = await _userService.GetUserAsync(id, HttpContext.RequestAborted);

            if (user == null)
            {
                return NotFound();
            }

            ChangeRoleViewModel model = _mapper.Map<ChangeRoleViewModel>(user);
            model.Input = input;

            bool needsAgentDetails = input.NewRole == Roles.Agent && !model.HasAgentProfile;

            if (!needsAgentDetails)
            {
                ModelState.Remove(InputField(nameof(input.FirstName)));
                ModelState.Remove(InputField(nameof(input.LastName)));
                ModelState.Remove(InputField(nameof(input.Phone)));
                ModelState.Remove(InputField(nameof(input.AgencyName)));
            }
            else if (await _agentService.PhoneExistsAsync(input.Phone, cancellationToken: HttpContext.RequestAborted))
            {
                ModelState.AddModelError(InputField(nameof(input.Phone)), PhoneTakenMessage);
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            ChangeUserRoleRequestData request = _mapper.Map<ChangeUserRoleRequestData>(input);
            request.UserId = id;

            OperationResponseData result = await _userService.ChangeRoleAsync(request, HttpContext.RequestAborted);

            if (!result.Succeeded)
            {
                foreach (string error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error);
                }

                return View(model);
            }

            TempData[TempDataKeys.SuccessMessage] = RoleChangedMessage;
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(string id)
        {
            if (IsCurrentUser(id))
            {
                return RedirectWithError(CannotChangeOwnAccountMessage);
            }

            GetUserResponseData? user = await _userService.GetUserAsync(id, HttpContext.RequestAborted);

            if (user == null)
            {
                return NotFound();
            }

            UserListViewModel model = _mapper.Map<UserListViewModel>(user, options => options.Items[MappingItemKeys.CurrentUserId] = CurrentUserId);

            if (model.IsAdministrator)
            {
                return RedirectWithError(CannotDeleteAdministratorMessage);
            }

            return View(model);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            if (IsCurrentUser(id))
            {
                return RedirectWithError(CannotChangeOwnAccountMessage);
            }

            OperationResponseData result = await _userService.DeleteUserAsync(id, HttpContext.RequestAborted);

            if (!result.Succeeded)
            {
                return RedirectWithError(string.Join(" ", result.Errors));
            }

            TempData[TempDataKeys.SuccessMessage] = UserDeletedMessage;
            return RedirectToAction(nameof(Index));
        }

        private static string InputField(string name)
        {
            return $"{nameof(ChangeRoleViewModel.Input)}.{name}";
        }

        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        private bool IsCurrentUser(string id)
        {
            return id == CurrentUserId;
        }

        private IActionResult RedirectWithError(string message)
        {
            TempData[TempDataKeys.ErrorMessage] = message;
            return RedirectToAction(nameof(Index));
        }
    }
}
