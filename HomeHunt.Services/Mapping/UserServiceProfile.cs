using AutoMapper;
using HomeHunt.Service.Data.Agents.Request;
using HomeHunt.Service.Data.Users.Request;

namespace HomeHunt.Services.Mapping
{
    public class UserServiceProfile : Profile
    {
        public UserServiceProfile()
        {
            CreateMap<ChangeUserRoleRequestData, UpgradeToAgentRequestData>();
        }
    }
}
