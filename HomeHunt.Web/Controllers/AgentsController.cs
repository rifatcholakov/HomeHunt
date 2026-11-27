using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Agents;
using HomeHunt.Service.Data.Agents.Request;
using HomeHunt.Service.Data.Agents.Response;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Mvc;
using HomeHunt.Common;
using static HomeHunt.Common.Messages.Agent;

namespace HomeHunt.Controllers
{
    public class AgentsController : Controller
    {
        private readonly IAgentService _agentService;
        private readonly IMapper _mapper;

        public AgentsController(IAgentService agentService, IMapper mapper)
        {
            _agentService = agentService;
            _mapper = mapper;
        }

        public async Task<IActionResult> Index(int page = 1)
        {
            PagedResponseData<GetAllAgentsResponseData> response = await _agentService.GetAllAgentsAsync(page, DisplayConstants.TablePageSize);

            return View(_mapper.Map<PagedViewModel<AgentListViewModel>>(response));
        }

        public async Task<IActionResult> Details(int id)
        {
            GetAgentDetailsResponseData? agent = await _agentService.GetAgentDetailsAsync(id);

            if (agent == null)
            {
                return NotFound();
            }

            return View(_mapper.Map<AgentDetailsViewModel>(agent));
        }

        [Authorize(Policy = Policies.CanManageAgents)]
        public async Task<IActionResult> Edit(int id)
        {
            GetAgentForEditResponseData? agent = await _agentService.GetAgentForEditAsync(id);

            if (agent == null)
            {
                return NotFound();
            }

            return View(_mapper.Map<AgentFormViewModel>(agent));
        }

        [Authorize(Policy = Policies.CanManageAgents)]
        [HttpPost]
        public async Task<IActionResult> Edit(int id, AgentFormViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (await _agentService.PhoneExistsAsync(model.Phone, id))
            {
                ModelState.AddModelError(nameof(model.Phone), PhoneTakenMessage);
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            bool updated = await _agentService.UpdateAgentAsync(id, _mapper.Map<AgentProfileRequestData>(model));

            if (!updated)
            {
                return NotFound();
            }

            TempData[TempDataKeys.SuccessMessage] = UpdatedMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize(Policy = Policies.CanManageAgents)]
        public async Task<IActionResult> Delete(int id)
        {
            GetAgentDetailsResponseData? agent = await _agentService.GetAgentDetailsAsync(id);

            if (agent == null)
            {
                return NotFound();
            }

            return View(_mapper.Map<AgentDetailsViewModel>(agent));
        }

        [Authorize(Policy = Policies.CanManageAgents)]
        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            bool deleted = await _agentService.DeleteAgentAsync(id);

            if (!deleted)
            {
                return NotFound();
            }

            TempData[TempDataKeys.SuccessMessage] = DeletedMessage;
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Policy = Policies.CanManageAgents)]
        public IActionResult Create()
        {
            return View(new AgentCreateViewModel());
        }

        [Authorize(Policy = Policies.CanManageAgents)]
        [HttpPost]
        public async Task<IActionResult> Create(AgentCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (await _agentService.EmailExistsAsync(model.Email))
            {
                ModelState.AddModelError(nameof(model.Email), EmailExistsMessage);
            }

            if (await _agentService.PhoneExistsAsync(model.Phone))
            {
                ModelState.AddModelError(nameof(model.Phone), PhoneTakenMessage);
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            OperationResponseData result = await _agentService.CreateAgentAsync(_mapper.Map<CreateAgentRequestData>(model));

            if (!result.Succeeded)
            {
                foreach (string error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error);
                }

                return View(model);
            }

            TempData[TempDataKeys.SuccessMessage] = CreatedMessage;
            return RedirectToAction(nameof(Index));
        }
    }
}
