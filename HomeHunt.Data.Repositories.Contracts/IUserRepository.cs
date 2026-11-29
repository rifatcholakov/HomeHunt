using HomeHunt.Common;

namespace HomeHunt.Data.Repositories.Contracts
{
    /// <summary>Read-only access to accounts and their roles. Accounts are created, changed and removed through Identity's UserManager, so this repository has no write methods.</summary>
    public interface IUserRepository
    {
        Task<int> CountAsync(CancellationToken cancellationToken = default);

        Task<PagedResponseData<UserSummary>> GetPagedAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default);

        Task<UserSummary?> GetAsync(string id, CancellationToken cancellationToken = default);

        /// <summary>The role names of each of the given users, keyed by user id.</summary>
        Task<Dictionary<string, List<string>>> GetRoleNamesAsync(IReadOnlyCollection<string> userIds, CancellationToken cancellationToken = default);
    }
}
