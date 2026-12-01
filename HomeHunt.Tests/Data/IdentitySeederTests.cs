using HomeHunt.Common;
using HomeHunt.Data;
using HomeHunt.Data.Models;
using HomeHunt.Tests.TestSupport;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HomeHunt.Tests.Data
{
    public class IdentitySeederTests
    {
        private static ServiceProvider BuildServices(string? adminPassword = "Adm1n#Hunt24")
        {
            Dictionary<string, string?> settings = new Dictionary<string, string?>
            {
                [ConfigKeys.AdminEmail] = "admin@homehunt.bg",
                [ConfigKeys.AdminPassword] = adminPassword,
                [ConfigKeys.DemoUserEmail] = "demo.user@homehunt.bg",
                [ConfigKeys.DemoUserPassword] = "Us3r#Hunt24",
                [ConfigKeys.DemoAgentPassword] = "Ag3nt#Hunt24"
            };

            string databaseName = Guid.NewGuid().ToString();

            return new ServiceCollection()
                .AddLogging()
                .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(settings).Build())
                .AddDbContext<ApplicationDbContext>(options => options
                    .UseInMemoryDatabase(databaseName)
                    .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)))
                .AddIdentityCore<IdentityUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .Services
                .BuildServiceProvider();
        }

        private static async Task<ApplicationDbContext> PrepareDatabaseAsync(ServiceProvider services)
        {
            ApplicationDbContext context = services.GetRequiredService<ApplicationDbContext>();
            context.Locations.AddRange(SeedData.GetLocations());
            await context.SaveChangesAsync();
            return context;
        }

        [Fact]
        public async Task Seed_CreatesRolesAndUsers()
        {
            using ServiceProvider services = BuildServices();
            await PrepareDatabaseAsync(services);

            await IdentitySeeder.SeedAsync(services);

            RoleManager<IdentityRole> roles = services.GetRequiredService<RoleManager<IdentityRole>>();
            UserManager<IdentityUser> users = services.GetRequiredService<UserManager<IdentityUser>>();
            foreach (string role in Roles.All)
            {
                Assert.True(await roles.RoleExistsAsync(role));
            }

            IdentityUser admin = (await users.FindByEmailAsync("admin@homehunt.bg"))!;
            IdentityUser demo = (await users.FindByEmailAsync("demo.user@homehunt.bg"))!;
            Assert.Equal(new[] { Roles.Administrator }, await users.GetRolesAsync(admin));
            Assert.Equal(new[] { Roles.User }, await users.GetRolesAsync(demo));
        }

        [Fact]
        public async Task Seed_CreatesDemoAgents()
        {
            using ServiceProvider services = BuildServices();
            ApplicationDbContext context = await PrepareDatabaseAsync(services);

            await IdentitySeeder.SeedAsync(services);

            UserManager<IdentityUser> users = services.GetRequiredService<UserManager<IdentityUser>>();
            DemoAgent[] demoAgents = SeedData.GetDemoAgents();
            Assert.Equal(demoAgents.Length, await context.Agents.CountAsync());
            Assert.True(await context.Properties.AnyAsync());
            foreach (Agent agent in await context.Agents.ToListAsync())
            {
                IdentityUser user = (await users.FindByIdAsync(agent.UserId))!;
                Assert.Equal(new[] { Roles.Agent }, await users.GetRolesAsync(user));
            }
        }

        [Fact]
        public async Task Seed_RunTwiceNoDuplicates()
        {
            using ServiceProvider services = BuildServices();
            ApplicationDbContext context = await PrepareDatabaseAsync(services);

            await IdentitySeeder.SeedAsync(services);
            int agents = await context.Agents.CountAsync();
            int properties = await context.Properties.CountAsync();
            int users = await context.Users.CountAsync();

            await IdentitySeeder.SeedAsync(services);

            Assert.Equal(agents, await context.Agents.CountAsync());
            Assert.Equal(properties, await context.Properties.CountAsync());
            Assert.Equal(users, await context.Users.CountAsync());
        }

        [Fact]
        public async Task Seed_OneRolePerUser()
        {
            using ServiceProvider services = BuildServices();
            ApplicationDbContext context = await PrepareDatabaseAsync(services);
            await IdentitySeeder.SeedAsync(services);
            UserManager<IdentityUser> users = services.GetRequiredService<UserManager<IdentityUser>>();

            IdentityUser stray = new IdentityUser { UserName = "nikolay.iliev@gmail.com", Email = "nikolay.iliev@gmail.com" };
            await users.CreateAsync(stray, "Rila#Mountain7");
            await users.AddToRoleAsync(stray, Roles.Agent);
            await users.AddToRoleAsync(stray, Roles.User);

            IdentityUser agentWithoutRole = new IdentityUser { UserName = "stoyan.kolev@abv.bg", Email = "stoyan.kolev@abv.bg" };
            await users.CreateAsync(agentWithoutRole, "Vitosha#Peak9");
            context.Agents.Add(new Agent { FirstName = "Stoyan", LastName = "Kolev", Phone = "+359877456321", UserId = agentWithoutRole.Id });
            await context.SaveChangesAsync();

            IdentityUser userWithoutRole = new IdentityUser { UserName = "elena.stoyanova@gmail.com", Email = "elena.stoyanova@gmail.com" };
            await users.CreateAsync(userWithoutRole, "Pirin#Trail5");

            await IdentitySeeder.SeedAsync(services);

            Assert.Equal(new[] { Roles.Agent }, await users.GetRolesAsync(stray));
            Assert.Equal(new[] { Roles.Agent }, await users.GetRolesAsync(agentWithoutRole));
            Assert.Equal(new[] { Roles.User }, await users.GetRolesAsync(userWithoutRole));
        }

        [Fact]
        public async Task Seed_CreateFailureThrows()
        {
            using ServiceProvider services = BuildServices(adminPassword: "123");
            await PrepareDatabaseAsync(services);

            InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(() => IdentitySeeder.SeedAsync(services));

            Assert.StartsWith(Messages.Account.AdminCreateFailedMessage, exception.Message);
        }
    }

    public class SeedDataTests
    {
        [Fact]
        public void Locations_UniqueByCityAndNeighborhood()
        {
            Location[] locations = SeedData.GetLocations();

            Assert.NotEmpty(locations);
            Assert.Equal(locations.Length, locations.Select(l => (l.City, l.Neighborhood)).Distinct().Count());
            Assert.Equal(locations.Length, locations.Select(l => l.Id).Distinct().Count());
        }

        [Fact]
        public void DemoAgents_UniqueEmailsAndPhones()
        {
            DemoAgent[] agents = SeedData.GetDemoAgents();

            Assert.NotEmpty(agents);
            Assert.Equal(agents.Length, agents.Select(a => a.Email).Distinct().Count());
            Assert.Equal(agents.Length, agents.Select(a => a.Phone).Distinct().Count());
            Assert.Equal(agents.Length, agents.Select(a => a.Key).Distinct().Count());
        }

        [Fact]
        public void Properties_ReferenceExistingData()
        {
            HashSet<int> locationIds = SeedData.GetLocations().Select(l => l.Id).ToHashSet();
            HashSet<int> agentKeys = SeedData.GetDemoAgents().Select(a => a.Key).ToHashSet();

            Property[] properties = SeedData.GetProperties();

            Assert.NotEmpty(properties);
            Assert.All(properties, p =>
            {
                Assert.Contains(p.LocationId, locationIds);
                Assert.Contains(p.AgentId, agentKeys);
            });
        }

        [Fact]
        public void Properties_MostHaveSeveralImages()
        {
            Property[] withImages = SeedData.GetProperties().Where(p => p.Images.Count > 0).ToArray();

            Assert.NotEmpty(withImages);
            Assert.All(withImages, p => Assert.True(p.Images.Count >= 2, p.Title));
            Assert.All(withImages, p => Assert.True(p.Images.Count <= ValidationConstants.Property.MaxImagesPerProperty, p.Title));
        }

        [Fact]
        public void Properties_SomeHaveNoImages()
        {
            Property[] withoutImages = SeedData.GetProperties().Where(p => p.Images.Count == 0).ToArray();

            Assert.True(withoutImages.Length >= 2);
        }

        [Fact]
        public void PropertyImages_AreHttpsLinksInOrder()
        {
            foreach (Property property in SeedData.GetProperties())
            {
                Assert.Equal(Enumerable.Range(0, property.Images.Count), property.Images.Select(i => i.SortOrder));
                Assert.All(property.Images, i => Assert.StartsWith("https://", i.Url));
                Assert.Equal(property.Images.Count, property.Images.Select(i => i.Url).Distinct().Count());
            }
        }
    }
}
