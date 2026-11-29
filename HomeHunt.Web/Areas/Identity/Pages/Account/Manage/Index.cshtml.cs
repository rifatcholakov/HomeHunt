using System.Security.Claims;
using AutoMapper;
using HomeHunt.Common;
using HomeHunt.Extensions;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Agents;
using HomeHunt.Service.Data.Agents.Request;
using HomeHunt.Service.Data.Agents.Response;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using static HomeHunt.Common.Messages.Account;
using static HomeHunt.Common.Messages.Agent;

namespace HomeHunt.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly IAgentService _agentService;
        private readonly IMapper _mapper;

        public IndexModel(IAgentService agentService, IMapper mapper)
        {
            _agentService = agentService;
            _mapper = mapper;
        }

        [BindProperty]
        public AgentFormViewModel Input { get; set; } = new AgentFormViewModel();

        public string Email => User.Identity?.Name ?? string.Empty;

        public string Role => User.GetRole();

        public bool IsAgent { get; private set; }

        public async Task<IActionResult> OnGetAsync()
        {
            int? agentId = await GetOwnAgentIdAsync();

            if (agentId == null)
            {
                return Page();
            }

            GetAgentForEditResponseData? agent = await _agentService.GetAgentForEditAsync(agentId.Value, HttpContext.RequestAborted);

            if (agent == null)
            {
                return Page();
            }

            IsAgent = true;
            Input = _mapper.Map<AgentFormViewModel>(agent);

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            int? agentId = await GetOwnAgentIdAsync();

            if (agentId == null)
            {
                return RedirectToPage();
            }

            IsAgent = true;
            Input.Id = agentId.Value;
            Input.Email = Email;
            ModelState.Remove($"{nameof(Input)}.{nameof(Input.Email)}");

            if (await _agentService.PhoneExistsAsync(Input.Phone, agentId.Value, HttpContext.RequestAborted))
            {
                ModelState.AddModelError($"{nameof(Input)}.{nameof(Input.Phone)}", PhoneTakenMessage);
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            OperationResponseData result = await _agentService.UpdateAgentAsync(agentId.Value, _mapper.Map<AgentProfileRequestData>(Input), HttpContext.RequestAborted);

            if (result.NotFound)
            {
                return RedirectToPage();
            }

            if (!result.Succeeded)
            {
                foreach (string error in result.Errors)
                {
                    ModelState.AddModelError($"{nameof(Input)}.{nameof(Input.Phone)}", error);
                }

                return Page();
            }

            TempData[TempDataKeys.SuccessMessage] = ProfileUpdatedMessage;
            return RedirectToPage();
        }

        private async Task<int?> GetOwnAgentIdAsync()
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            return await _agentService.GetAgentIdByUserIdAsync(userId, HttpContext.RequestAborted);
        }
    }
}
