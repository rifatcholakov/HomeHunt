using AutoMapper;
using HomeHunt.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HomeHunt.Tests.TestSupport
{
    public static class TestMapper
    {
        private static readonly Lazy<ServiceProvider> Provider = new Lazy<ServiceProvider>(() =>
            new ServiceCollection()
                .AddLogging()
                .AddAutoMapper(options => { }, typeof(PropertyService).Assembly)
                .BuildServiceProvider());

        public static IMapper Mapper => Provider.Value.GetRequiredService<IMapper>();

        public static IConfigurationProvider Configuration => Provider.Value.GetRequiredService<IConfigurationProvider>();
    }
}
