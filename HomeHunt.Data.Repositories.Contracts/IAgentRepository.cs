using HomeHunt.Common;
using HomeHunt.Data.Models;

namespace HomeHunt.Data.Repositories.Contracts
{
    public interface IAgentRepository : IRepository<Agent>
    {
        Task<PagedResponseData<TDto>> GetPagedAsync<TDto>(int page, int pageSize, CancellationToken cancellationToken = default);

        /// <summary>Reads one agent as the requested read model.</summary>
        Task<TDto?> GetAsync<TDto>(int id, CancellationToken cancellationToken = default);

        /// <summary>Reads every agent, ordered by name.</summary>
        Task<List<TDto>> GetAllAsync<TDto>(CancellationToken cancellationToken = default);

        /// <summary>Reads the agents with the most properties.</summary>
        Task<List<TDto>> GetTopAsync<TDto>(int count, CancellationToken cancellationToken = default);

        Task<Agent?> FindAsync(int id, CancellationToken cancellationToken = default);

        Task<Agent?> FindByUserIdAsync(string userId, CancellationToken cancellationToken = default);

        /// <summary>Loads an agent with their account, properties and the images of those properties, so all of it can be removed.</summary>
        Task<Agent?> FindWithPropertiesAsync(int id, CancellationToken cancellationToken = default);

        Task<int?> GetIdByUserIdAsync(string userId, CancellationToken cancellationToken = default);

        Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);

        Task<bool> ExistsForUserAsync(string userId, CancellationToken cancellationToken = default);

        Task<bool> PhoneExistsAsync(string phone, int excludeId, CancellationToken cancellationToken = default);
    }
}
