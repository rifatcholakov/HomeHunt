using HomeHunt.Common;
using HomeHunt.Service.Data.Agents.Request;
using HomeHunt.Service.Data.Agents.Response;

namespace HomeHunt.Service.Data.Agents
{
    public interface IAgentService
    {
        Task<PagedResponseData<GetAllAgentsResponseData>> GetAllAgentsAsync(int page, int pageSize, CancellationToken cancellationToken = default);

        Task<GetAgentDetailsResponseData?> GetAgentDetailsAsync(int id, CancellationToken cancellationToken = default);

        Task<bool> DeleteAgentAsync(int id, CancellationToken cancellationToken = default);

        Task<bool> AgentExistsAsync(int id, CancellationToken cancellationToken = default);

        Task<int?> GetAgentIdByUserIdAsync(string userId, CancellationToken cancellationToken = default);

        Task<IEnumerable<GetAgentOptionsResponseData>> GetAgentOptionsAsync(CancellationToken cancellationToken = default);

        Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);

        Task<bool> PhoneExistsAsync(string phone, int excludeId = 0, CancellationToken cancellationToken = default);

        Task<GetAgentForEditResponseData?> GetAgentForEditAsync(int id, CancellationToken cancellationToken = default);

        Task<OperationResponseData> CreateAgentAsync(CreateAgentRequestData request, CancellationToken cancellationToken = default);

        Task<OperationResponseData> UpgradeToAgentAsync(UpgradeToAgentRequestData request, CancellationToken cancellationToken = default);

        Task<OperationResponseData> UpdateAgentAsync(int id, AgentProfileRequestData request, CancellationToken cancellationToken = default);
    }
}
