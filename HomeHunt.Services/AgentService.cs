using AutoMapper;
using HomeHunt.Common;
using HomeHunt.Data;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Agents;
using HomeHunt.Service.Data.Agents.Request;
using HomeHunt.Service.Data.Agents.Response;
using Microsoft.AspNetCore.Identity;

namespace HomeHunt.Services
{
    public class AgentService : IAgentService
    {
        private readonly IAgentRepository _agents;
        private readonly IPropertyRepository _properties;
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IPropertyImageManager _images;
        private readonly IMapper _mapper;

        public AgentService(
            IAgentRepository agents,
            IPropertyRepository properties,
            IUnitOfWork unitOfWork,
            UserManager<IdentityUser> userManager,
            IPropertyImageManager images,
            IMapper mapper)
        {
            _agents = agents;
            _properties = properties;
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _images = images;
            _mapper = mapper;
        }

        public async Task<PagedResponseData<GetAllAgentsResponseData>> GetAllAgentsAsync(int page, int pageSize, CancellationToken cancellationToken = default)
        {
            return await _agents.GetPagedAsync<GetAllAgentsResponseData>(page, pageSize, cancellationToken);
        }

        public async Task<GetAgentDetailsResponseData?> GetAgentDetailsAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _agents.GetAsync<GetAgentDetailsResponseData>(id, cancellationToken);
        }

        public async Task<bool> DeleteAgentAsync(int id, CancellationToken cancellationToken = default)
        {
            Agent? agent = await _agents.FindWithPropertiesAsync(id, cancellationToken);

            if (agent == null)
            {
                return false;
            }

            IdentityUser user = agent.User;
            List<PropertyImage> images = agent.Properties.SelectMany(p => p.Images).ToList();

            _properties.Remove(agent.Properties);
            _agents.Remove(agent);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _images.DeleteFromStorageAsync(images);

            await _userManager.DeleteAsync(user);
            return true;
        }

        public async Task<bool> AgentExistsAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _agents.ExistsAsync(id, cancellationToken);
        }

        public async Task<int?> GetAgentIdByUserIdAsync(string userId, CancellationToken cancellationToken = default)
        {
            return await _agents.GetIdByUserIdAsync(userId, cancellationToken);
        }

        public async Task<IEnumerable<GetAgentOptionsResponseData>> GetAgentOptionsAsync(CancellationToken cancellationToken = default)
        {
            return await _agents.GetAllAsync<GetAgentOptionsResponseData>(cancellationToken);
        }

        public async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
        {
            return await _userManager.FindByEmailAsync(email) != null;
        }

        public async Task<bool> PhoneExistsAsync(string phone, int excludeId = 0, CancellationToken cancellationToken = default)
        {
            return await _agents.PhoneExistsAsync(phone, excludeId, cancellationToken);
        }

        public async Task<GetAgentForEditResponseData?> GetAgentForEditAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _agents.GetAsync<GetAgentForEditResponseData>(id, cancellationToken);
        }

        public async Task<OperationResponseData> UpdateAgentAsync(int id, AgentProfileRequestData request, CancellationToken cancellationToken = default)
        {
            OperationResponseData response = new OperationResponseData();

            Agent? agent = await _agents.FindAsync(id, cancellationToken);

            if (agent == null)
            {
                response.NotFound = true;
                return response;
            }

            _mapper.Map(request, agent);

            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DataUpdateException ex) when (ex.IsDuplicate)
            {
                response.Errors.Add(Messages.Agent.PhoneTakenMessage);
                return response;
            }

            response.Succeeded = true;
            return response;
        }

        public async Task<OperationResponseData> CreateAgentAsync(CreateAgentRequestData request, CancellationToken cancellationToken = default)
        {
            OperationResponseData response = new OperationResponseData();

            string email = request.Email.ToLowerInvariant();

            IdentityUser user = new IdentityUser
            {
                UserName = email,
                Email = email
            };

            IdentityResult createResult = await _userManager.CreateAsync(user, request.Password);

            if (!createResult.Succeeded)
            {
                response.Errors.AddRange(createResult.Errors.Select(e => e.Description));
                return response;
            }

            IdentityResult roleResult = await _userManager.SetSingleRoleAsync(user, Roles.Agent);

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                response.Errors.AddRange(roleResult.Errors.Select(e => e.Description));
                return response;
            }

            Agent agent = _mapper.Map<Agent>(request);
            agent.UserId = user.Id;

            try
            {
                _agents.Add(agent);
                await _unitOfWork.SaveChangesAsync();
            }
            catch (DataUpdateException ex)
            {
                _agents.Remove(agent);
                await _userManager.DeleteAsync(user);
                response.Errors.Add(SaveFailedMessage(ex));
                return response;
            }

            response.Succeeded = true;
            return response;
        }

        public async Task<OperationResponseData> UpgradeToAgentAsync(UpgradeToAgentRequestData request, CancellationToken cancellationToken = default)
        {
            OperationResponseData response = new OperationResponseData();

            IdentityUser? user = await _userManager.FindByIdAsync(request.UserId);

            if (user == null)
            {
                response.Errors.Add(Messages.Agent.SaveFailedMessage);
                return response;
            }

            if (await _agents.ExistsForUserAsync(user.Id, cancellationToken))
            {
                response.Errors.Add(Messages.Agent.AlreadyAgentMessage);
                return response;
            }

            IdentityResult roleResult = await _userManager.SetSingleRoleAsync(user, Roles.Agent);

            if (!roleResult.Succeeded)
            {
                response.Errors.AddRange(roleResult.Errors.Select(e => e.Description));
                return response;
            }

            Agent agent = _mapper.Map<Agent>(request);
            agent.UserId = user.Id;

            try
            {
                _agents.Add(agent);
                await _unitOfWork.SaveChangesAsync();
            }
            catch (DataUpdateException ex)
            {
                _agents.Remove(agent);
                await _userManager.SetSingleRoleAsync(user, Roles.User);
                response.Errors.Add(SaveFailedMessage(ex));
                return response;
            }

            response.Succeeded = true;
            return response;
        }

        private static string SaveFailedMessage(DataUpdateException exception)
        {
            return exception.IsDuplicate
                ? Messages.Agent.PhoneTakenMessage
                : Messages.Agent.SaveFailedMessage;
        }
    }
}
