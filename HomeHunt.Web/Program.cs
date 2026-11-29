using HomeHunt.Authorization;
using HomeHunt.Common;
using HomeHunt.Data;
using HomeHunt.Data.Repositories;
using HomeHunt.Security;
using HomeHunt.Service.Data.Agents;
using HomeHunt.Service.Data.Dashboard;
using HomeHunt.Service.Data.Favorites;
using HomeHunt.Service.Data.Images;
using HomeHunt.Service.Data.Locations;
using HomeHunt.Service.Data.Properties;
using HomeHunt.Service.Data.Users;
using HomeHunt.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HomeHunt
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));
            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.AddDefaultIdentity<IdentityUser>(options =>
                {
                    options.SignIn.RequireConfirmedAccount = false;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(Policies.CanManageProperties, policy => policy.RequireRole(Roles.Administrator, Roles.Agent));
                options.AddPolicy(Policies.CanModifyProperty, policy => policy.AddRequirements(new PropertyOwnerRequirement()));
                options.AddPolicy(Policies.CanManageLocations, policy => policy.RequireRole(Roles.Administrator));
                options.AddPolicy(Policies.CanManageAgents, policy => policy.RequireRole(Roles.Administrator));
                options.AddPolicy(Policies.CanAccessAdmin, policy => policy.RequireRole(Roles.Administrator));
            });

            CookieSecurePolicy cookieSecurePolicy = builder.Environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;

            builder.Services.ConfigureApplicationCookie(options => options.Cookie.SecurePolicy = cookieSecurePolicy);
            builder.Services.AddAntiforgery(options => options.Cookie.SecurePolicy = cookieSecurePolicy);

            builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);

            builder.Services.AddSingleton<IAuthorizationHandler, PropertyOwnerHandler>();

            builder.Services.DisableUnusedIdentityPages();

            builder.Services.AddControllersWithViews(options =>
            {
                options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
            });

            builder.Services.Configure<CloudinaryOptions>(builder.Configuration.GetSection(CloudinaryOptions.SectionName));
            builder.Services.AddSingleton<IImageStorageService, CloudinaryImageStorageService>();
            builder.Services.AddScoped<IPropertyImageManager, PropertyImageManager>();

            builder.Services.AddAutoMapper(
                options => options.LicenseKey = builder.Configuration["AutoMapper:LicenseKey"],
                typeof(Program).Assembly,
                typeof(PropertyService).Assembly);

            builder.Services.AddRepositories();

            builder.Services.AddScoped<IPropertyService, PropertyService>();
            builder.Services.AddScoped<ILocationService, LocationService>();
            builder.Services.AddScoped<IAgentService, AgentService>();
            builder.Services.AddScoped<IFavoriteService, FavoriteService>();
            builder.Services.AddScoped<IDashboardService, DashboardService>();
            builder.Services.AddScoped<IUserService, UserService>();

            var app = builder.Build();

            using (IServiceScope scope = app.Services.CreateScope())
            {
                await IdentitySeeder.SeedAsync(scope.ServiceProvider);
            }

            if (app.Environment.IsDevelopment())
            {
                app.Services.GetRequiredService<AutoMapper.IConfigurationProvider>().AssertConfigurationIsValid();
            }

            if (app.Configuration.GetSection(CloudinaryOptions.SectionName).Get<CloudinaryOptions>()?.IsConfigured != true)
            {
                app.Logger.LogWarning(Messages.Configuration.CloudinaryNotConfiguredMessage);
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseStatusCodePagesWithReExecute("/Error/{0}");

            app.UseSecurityHeaders();

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");
            app.MapRazorPages();

            app.Run();
        }
    }
}
