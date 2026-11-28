using HomeHunt.Common;
using AutoMapper;
using HomeHunt.Service.Data;
using HomeHunt.ViewModels;

namespace HomeHunt.Mapping
{
    public class PagedViewModelConverter<TSource, TDestination> : ITypeConverter<PagedResponseData<TSource>, PagedViewModel<TDestination>>
    {
        public PagedViewModel<TDestination> Convert(
            PagedResponseData<TSource> source,
            PagedViewModel<TDestination> destination,
            ResolutionContext context)
        {
            return new PagedViewModel<TDestination>
            {
                Items = context.Mapper.Map<List<TDestination>>(source.Items),
                Pagination = context.Mapper.Map<PaginationViewModel>(source)
            };
        }
    }
}
