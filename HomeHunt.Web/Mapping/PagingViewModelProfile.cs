using HomeHunt.Common;
using AutoMapper;
using HomeHunt.Service.Data;
using HomeHunt.ViewModels;

namespace HomeHunt.Mapping
{
    public class PagingViewModelProfile : Profile
    {
        public PagingViewModelProfile()
        {
            CreateMap(typeof(PagedResponseData<>), typeof(PaginationViewModel))
                .ForMember(nameof(PaginationViewModel.CurrentPage), o => o.MapFrom(nameof(PagedResponseData<object>.Page)))
                .ForMember(nameof(PaginationViewModel.VisiblePages), o => o.Ignore());

            CreateMap(typeof(PagedResponseData<>), typeof(PagedViewModel<>))
                .ConvertUsing(typeof(PagedViewModelConverter<,>));
        }
    }
}
