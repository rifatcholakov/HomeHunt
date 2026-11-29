using HomeHunt.Data.Repositories.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace HomeHunt.Data.Repositories
{
    public static class RepositoryServiceCollectionExtensions
    {
        /// <summary>Registers every repository and the unit of work. AutoMapper must be registered as well, because the repositories project to read models with it.</summary>
        public static IServiceCollection AddRepositories(this IServiceCollection services)
        {
            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<IPropertyRepository, PropertyRepository>();
            services.AddScoped<IAgentRepository, AgentRepository>();
            services.AddScoped<ILocationRepository, LocationRepository>();
            services.AddScoped<IFavoriteRepository, FavoriteRepository>();
            services.AddScoped<IUserRepository, UserRepository>();

            return services;
        }
    }
}
