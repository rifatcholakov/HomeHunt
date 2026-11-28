using HomeHunt.Common;
using HomeHunt.Service.Data.Users.Request;
using HomeHunt.Service.Data.Users.Response;

namespace HomeHunt.Service.Data.Users
{
    public interface IUserService
    {
        Task<PagedResponseData<GetUserResponseData>> GetUsersAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default);

        Task<GetUserResponseData?> GetUserAsync(string id, CancellationToken cancellationToken = default);

        Task<OperationResponseData> ChangeRoleAsync(ChangeUserRoleRequestData request, CancellationToken cancellationToken = default);

        Task<OperationResponseData> DeleteUserAsync(string id, CancellationToken cancellationToken = default);
    }
}
