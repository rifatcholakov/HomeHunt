using AutoMapper;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Service.Data.Agents.Request;
using HomeHunt.Service.Data.Users.Request;
using HomeHunt.Service.Data.Users.Response;

namespace HomeHunt.Services.Mapping
{
    public class UserServiceProfile : Profile
    {
        public UserServiceProfile()
        {
            CreateMap<ChangeUserRoleRequestData, UpgradeToAgentRequestData>();

            CreateMap<UserSummary, GetUserResponseData>()
                .ForMember(d => d.Roles, o => o.Ignore());
        }
    }
}
