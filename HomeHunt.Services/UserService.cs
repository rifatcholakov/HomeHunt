using AutoMapper;
using HomeHunt.Common;
using HomeHunt.Data;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Agents;
using HomeHunt.Service.Data.Agents.Request;
using HomeHunt.Service.Data.Users;
using HomeHunt.Service.Data.Users.Request;
using HomeHunt.Service.Data.Users.Response;
using Microsoft.AspNetCore.Identity;

namespace HomeHunt.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _users;
        private readonly IAgentRepository _agents;
        private readonly IPropertyRepository _properties;
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IAgentService _agentService;
        private readonly IMapper _mapper;

        public UserService(
            IUserRepository users,
            IAgentRepository agents,
            IPropertyRepository properties,
            IUnitOfWork unitOfWork,
            UserManager<IdentityUser> userManager,
            IAgentService agentService,
            IMapper mapper)
        {
            _users = users;
            _agents = agents;
            _properties = properties;
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _agentService = agentService;
            _mapper = mapper;
        }

        public async Task<PagedResponseData<GetUserResponseData>> GetUsersAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            PagedResponseData<UserSummary> summaries = await _users.GetPagedAsync(search, page, pageSize, cancellationToken);

            PagedResponseData<GetUserResponseData> response = new PagedResponseData<GetUserResponseData>
            {
                Items = _mapper.Map<List<GetUserResponseData>>(summaries.Items),
                TotalCount = summaries.TotalCount,
                Page = summaries.Page,
                TotalPages = summaries.TotalPages
            };

            await LoadRolesAsync(response.Items, cancellationToken);

            return response;
        }

        public async Task<GetUserResponseData?> GetUserAsync(string id, CancellationToken cancellationToken = default)
        {
            UserSummary? summary = await _users.GetAsync(id, cancellationToken);

            if (summary == null)
            {
                return null;
            }

            GetUserResponseData user = _mapper.Map<GetUserResponseData>(summary);

            await LoadRolesAsync(new List<GetUserResponseData> { user }, cancellationToken);

            return user;
        }

        public async Task<OperationResponseData> ChangeRoleAsync(ChangeUserRoleRequestData request, CancellationToken cancellationToken = default)
        {
            OperationResponseData response = new OperationResponseData();

            if (!Roles.All.Contains(request.NewRole))
            {
                response.Errors.Add(Messages.Admin.RoleInvalidMessage);
                return response;
            }

            IdentityUser? user = await _userManager.FindByIdAsync(request.UserId);

            if (user == null)
            {
                response.Errors.Add(Messages.Admin.UserNotFoundMessage);
                return response;
            }

            IList<string> currentRoles = await _userManager.GetRolesAsync(user);
            string? currentRole = currentRoles.FirstOrDefault();

            if (currentRoles.Count == 1 && currentRole == request.NewRole)
            {
                response.Succeeded = true;
                return response;
            }

            Agent? agent = await _agents.FindByUserIdAsync(user.Id, cancellationToken);

            await using IUnitOfWorkTransaction transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

            List<string> errors = request.NewRole == Roles.Agent && agent == null
                ? await PromoteToAgentAsync(request, cancellationToken)
                : await ApplyRoleAsync(user, agent, request.NewRole, cancellationToken);

            if (errors.Count > 0)
            {
                response.Errors.AddRange(errors);
                return response;
            }

            await _userManager.UpdateSecurityStampAsync(user);
            await transaction.CommitAsync();

            response.Succeeded = true;
            return response;
        }

        public async Task<OperationResponseData> DeleteUserAsync(string id, CancellationToken cancellationToken = default)
        {
            OperationResponseData response = new OperationResponseData();

            IdentityUser? user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                response.Errors.Add(Messages.Admin.UserNotFoundMessage);
                return response;
            }

            if (await _userManager.IsInRoleAsync(user, Roles.Administrator))
            {
                response.Errors.Add(Messages.Admin.CannotDeleteAdministratorMessage);
                return response;
            }

            int? agentId = await _agentService.GetAgentIdByUserIdAsync(id, cancellationToken);

            if (agentId != null)
            {
                await _agentService.DeleteAgentAsync(agentId.Value, cancellationToken);
                response.Succeeded = true;
                return response;
            }

            IdentityResult result = await _userManager.DeleteAsync(user);

            if (!result.Succeeded)
            {
                response.Errors.AddRange(result.Errors.Select(e => e.Description));
                return response;
            }

            response.Succeeded = true;
            return response;
        }

        private async Task<List<string>> PromoteToAgentAsync(ChangeUserRoleRequestData request, CancellationToken cancellationToken)
        {
            OperationResponseData result = await _agentService.UpgradeToAgentAsync(_mapper.Map<UpgradeToAgentRequestData>(request), cancellationToken);

            return result.Errors.ToList();
        }

        private async Task<List<string>> ApplyRoleAsync(IdentityUser user, Agent? agent, string newRole, CancellationToken cancellationToken)
        {
            if (newRole == Roles.User && agent != null)
            {
                if (await _properties.AgentHasPropertiesAsync(agent.Id, cancellationToken))
                {
                    return new List<string> { Messages.Admin.AgentHasPropertiesMessage };
                }

                _agents.Remove(agent);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            IdentityResult result = await _userManager.SetSingleRoleAsync(user, newRole);

            return result.Errors.Select(e => e.Description).ToList();
        }

        private async Task LoadRolesAsync(List<GetUserResponseData> users, CancellationToken cancellationToken)
        {
            Dictionary<string, List<string>> rolesByUser = await _users.GetRoleNamesAsync(users.Select(u => u.Id).ToList(), cancellationToken);

            foreach (GetUserResponseData user in users)
            {
                user.Roles = rolesByUser.TryGetValue(user.Id, out List<string>? roles)
                    ? roles
                    : new List<string>();
            }
        }
    }
}
