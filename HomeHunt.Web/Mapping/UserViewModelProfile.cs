using AutoMapper;
using HomeHunt.Common;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Users.Request;
using HomeHunt.Service.Data.Users.Response;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HomeHunt.Mapping
{
    public class UserViewModelProfile : Profile
    {
        public UserViewModelProfile()
        {
            CreateMap<GetUserResponseData, UserListViewModel>()
                .ForMember(d => d.IsCurrentUser, o => o.MapFrom((s, _, _, context) => IsCurrentUser(s.Id, context)));

            CreateMap<PagedResponseData<GetUserResponseData>, UserIndexViewModel>()
                .ForMember(d => d.Search, o => o.Ignore())
                .ForMember(d => d.Pagination, o => o.MapFrom(s => s));

            CreateMap<GetUserResponseData, ChangeRoleViewModel>()
                .ForMember(d => d.UserId, o => o.MapFrom(s => s.Id))
                .ForMember(d => d.CurrentRole, o => o.MapFrom(s => s.Roles.FirstOrDefault() ?? string.Empty))
                .ForMember(d => d.HasAgentProfile, o => o.MapFrom(s => s.AgentId != null))
                .ForMember(d => d.RoleOptions, o => o.MapFrom(s => Roles.All
                    .Select(role => new SelectListItem { Value = role, Text = role })
                    .ToList()))
                .ForMember(d => d.Input, o => o.MapFrom(s => new ChangeRoleInputModel
                {
                    NewRole = s.Roles.FirstOrDefault() ?? string.Empty
                }));

            CreateMap<ChangeRoleInputModel, ChangeUserRoleRequestData>()
                .ForMember(d => d.UserId, o => o.Ignore());
        }

        private static bool IsCurrentUser(string userId, ResolutionContext context)
        {
            return context.Items.TryGetValue(MappingItemKeys.CurrentUserId, out object? currentUserId)
                && Equals(currentUserId, userId);
        }
    }
}
