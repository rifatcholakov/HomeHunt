using AutoMapper;
using AutoMapper.QueryableExtensions;
using HomeHunt.Common;
using HomeHunt.Data;
using HomeHunt.Data.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Agents;
using HomeHunt.Service.Data.Agents.Request;
using HomeHunt.Service.Data.Agents.Response;

namespace HomeHunt.Services
{
    public class AgentService : IAgentService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IPropertyImageManager _images;
        private readonly IMapper _mapper;

        public AgentService(ApplicationDbContext context, UserManager<IdentityUser> userManager, IPropertyImageManager images, IMapper mapper)
        {
            _context = context;
            _userManager = userManager;
            _images = images;
            _mapper = mapper;
        }

        public async Task<PagedResponseData<GetAllAgentsResponseData>> GetAllAgentsAsync(int page, int pageSize)
        {
            return await _context.Agents
                .AsNoTracking()
                .OrderBy(a => a.FirstName)
                .ThenBy(a => a.LastName)
                .ProjectTo<GetAllAgentsResponseData>(_mapper.ConfigurationProvider)
                .ToPagedAsync(page, pageSize);
        }

        public async Task<GetAgentDetailsResponseData?> GetAgentDetailsAsync(int id)
        {
            return await _context.Agents
                .AsNoTracking()
                .Where(a => a.Id == id)
                .ProjectTo<GetAgentDetailsResponseData>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> DeleteAgentAsync(int id)
        {
            Agent? agent = await _context.Agents
                .Include(a => a.Properties)
                    .ThenInclude(p => p.Images)
                .Include(a => a.User)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (agent == null)
            {
                return false;
            }

            IdentityUser user = agent.User;
            List<PropertyImage> images = agent.Properties.SelectMany(p => p.Images).ToList();

            _context.Properties.RemoveRange(agent.Properties);
            _context.Agents.Remove(agent);
            await _context.SaveChangesAsync();

            await _images.DeleteFromStorageAsync(images);

            await _userManager.DeleteAsync(user);
            return true;
        }

        public async Task<bool> AgentExistsAsync(int id)
        {
            return await _context.Agents
                .AnyAsync(a => a.Id == id);
        }

        public async Task<int?> GetAgentIdByUserIdAsync(string userId)
        {
            return await _context.Agents
                .AsNoTracking()
                .Where(a => a.UserId == userId)
                .Select(a => (int?)a.Id)
                .FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<GetAgentOptionsResponseData>> GetAgentOptionsAsync()
        {
            return await _context.Agents
                .AsNoTracking()
                .OrderBy(a => a.FirstName)
                .ThenBy(a => a.LastName)
                .ProjectTo<GetAgentOptionsResponseData>(_mapper.ConfigurationProvider)
                .ToListAsync();
        }

        public async Task<bool> EmailExistsAsync(string email)
        {
            return await _userManager.FindByEmailAsync(email) != null;
        }

        public async Task<bool> PhoneExistsAsync(string phone, int excludeId = 0)
        {
            return await _context.Agents
                .AnyAsync(a => a.Phone == phone && a.Id != excludeId);
        }

        public async Task<GetAgentForEditResponseData?> GetAgentForEditAsync(int id)
        {
            return await _context.Agents
                .AsNoTracking()
                .Where(a => a.Id == id)
                .ProjectTo<GetAgentForEditResponseData>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> UpdateAgentAsync(int id, AgentProfileRequestData request)
        {
            Agent? agent = await _context.Agents.FindAsync(id);

            if (agent == null)
            {
                return false;
            }

            _mapper.Map(request, agent);

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<OperationResponseData> CreateAgentAsync(CreateAgentRequestData request)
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
                _context.Agents.Add(agent);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                await _userManager.DeleteAsync(user);
                response.Errors.Add(Messages.Agent.SaveFailedMessage);
                return response;
            }

            response.Succeeded = true;
            return response;
        }

        public async Task<OperationResponseData> UpgradeToAgentAsync(UpgradeToAgentRequestData request)
        {
            OperationResponseData response = new OperationResponseData();

            IdentityUser? user = await _userManager.FindByIdAsync(request.UserId);

            if (user == null)
            {
                response.Errors.Add(Messages.Agent.SaveFailedMessage);
                return response;
            }

            bool alreadyAgent = await _context.Agents.AnyAsync(a => a.UserId == user.Id);

            if (alreadyAgent)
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
                _context.Agents.Add(agent);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                await _userManager.SetSingleRoleAsync(user, Roles.User);
                response.Errors.Add(Messages.Agent.SaveFailedMessage);
                return response;
            }

            response.Succeeded = true;
            return response;
        }
    }
}
