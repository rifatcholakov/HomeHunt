using HomeHunt.Data;
using HomeHunt.Data.Models;
using HomeHunt.Data.Repositories;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HomeHunt.Tests.Repositories
{
    public class RepositoryRegistrationTests
    {
        [Fact]
        public void AddRepositories_RegistersAll()
        {
            string databaseName = Guid.NewGuid().ToString();
            ServiceCollection services = new ServiceCollection();
            services.AddLogging();
            services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(databaseName));
            services.AddAutoMapper(options => { }, typeof(PropertyService).Assembly);
            services.AddRepositories();

            using ServiceProvider provider = services.BuildServiceProvider();
            using IServiceScope scope = provider.CreateScope();

            Assert.IsType<PropertyRepository>(scope.ServiceProvider.GetRequiredService<IPropertyRepository>());
            Assert.IsType<AgentRepository>(scope.ServiceProvider.GetRequiredService<IAgentRepository>());
            Assert.IsType<LocationRepository>(scope.ServiceProvider.GetRequiredService<ILocationRepository>());
            Assert.IsType<FavoriteRepository>(scope.ServiceProvider.GetRequiredService<IFavoriteRepository>());
            Assert.IsType<UserRepository>(scope.ServiceProvider.GetRequiredService<IUserRepository>());
            Assert.IsType<UnitOfWork>(scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
            Assert.IsType<Repository<PropertyImage>>(scope.ServiceProvider.GetRequiredService<IRepository<PropertyImage>>());
        }

        [Fact]
        public void MappingProfiles_AreValid()
        {
            ServiceCollection services = new ServiceCollection();
            services.AddLogging();
            services.AddAutoMapper(options => { }, typeof(PropertyService).Assembly);

            using ServiceProvider provider = services.BuildServiceProvider();

            provider.GetRequiredService<AutoMapper.IConfigurationProvider>().AssertConfigurationIsValid();
        }
    }
}
