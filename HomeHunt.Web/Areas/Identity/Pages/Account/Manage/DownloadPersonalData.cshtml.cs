using System.Text.Json;
using HomeHunt.Extensions;
using HomeHunt.Service.Data.Agents;
using HomeHunt.Service.Data.Agents.Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HomeHunt.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class DownloadPersonalDataModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IAgentService _agentService;
        private readonly ILogger<DownloadPersonalDataModel> _logger;

        public DownloadPersonalDataModel(
            UserManager<IdentityUser> userManager,
            IAgentService agentService,
            ILogger<DownloadPersonalDataModel> logger)
        {
            _userManager = userManager;
            _agentService = agentService;
            _logger = logger;
        }

        public IActionResult OnGet()
        {
            return NotFound();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            IdentityUser? user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound();
            }

            _logger.LogInformation("User {UserId} downloaded their personal data.", user.Id);

            Dictionary<string, object?> data = new Dictionary<string, object?>
            {
                ["Email"] = user.Email,
                ["Role"] = User.GetRole()
            };

            int? agentId = await _agentService.GetAgentIdByUserIdAsync(user.Id, HttpContext.RequestAborted);

            if (agentId != null)
            {
                GetAgentForEditResponseData? agent = await _agentService.GetAgentForEditAsync(agentId.Value, HttpContext.RequestAborted);

                if (agent != null)
                {
                    data["AgentProfile"] = new
                    {
                        agent.FirstName,
                        agent.LastName,
                        agent.Phone,
                        agent.AgencyName
                    };
                }
            }

            byte[] json = JsonSerializer.SerializeToUtf8Bytes(data, new JsonSerializerOptions { WriteIndented = true });

            return File(json, "application/json", "HomeHunt-personal-data.json");
        }
    }
}
