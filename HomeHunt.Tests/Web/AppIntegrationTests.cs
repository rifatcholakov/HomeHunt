using System.Net;
using System.Text.RegularExpressions;
using HomeHunt.Common;
using HomeHunt.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace HomeHunt.Tests.Web
{
    public class AppFactory : WebApplicationFactory<Program>
    {
        private readonly string _environment;
        private readonly string _databaseName = Guid.NewGuid().ToString();

        public AppFactory() : this("Development")
        {
        }

        protected AppFactory(string environment)
        {
            _environment = environment;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(_environment);
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                List<IConfigurationSource> deploySettings = configuration.Sources
                    .OfType<JsonConfigurationSource>()
                    .Where(source => source.Path == "appsettings.Production.json")
                    .Cast<IConfigurationSource>()
                    .ToList();

                foreach (IConfigurationSource source in deploySettings)
                {
                    configuration.Sources.Remove(source);
                }
            });
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                services.RemoveAll<DbContextOptions>();
                services.AddDbContext<ApplicationDbContext>(options => options
                    .UseInMemoryDatabase(_databaseName)
                    .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
            });
        }

        public string AdminEmail => Services.GetRequiredService<IConfiguration>()[ConfigKeys.AdminEmail]!;

        public string AdminPassword => Services.GetRequiredService<IConfiguration>()[ConfigKeys.AdminPassword]!;

        public string UserEmail => Services.GetRequiredService<IConfiguration>()[ConfigKeys.DemoUserEmail]!;

        public string UserPassword => Services.GetRequiredService<IConfiguration>()[ConfigKeys.DemoUserPassword]!;
    }

    public class ProductionAppFactory : AppFactory
    {
        public ProductionAppFactory() : base("Production")
        {
        }
    }

    public class NoCloudinaryAppFactory : AppFactory
    {
        public List<string> Warnings { get; } = new List<string>();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{CloudinaryOptions.SectionName}:{nameof(CloudinaryOptions.CloudName)}"] = "",
                [$"{CloudinaryOptions.SectionName}:{nameof(CloudinaryOptions.ApiKey)}"] = "",
                [$"{CloudinaryOptions.SectionName}:{nameof(CloudinaryOptions.ApiSecret)}"] = ""
            }));
            builder.ConfigureLogging(logging => logging.AddProvider(new WarningCollector(Warnings)));
        }

        private sealed class WarningCollector : ILoggerProvider
        {
            private readonly List<string> _warnings;

            public WarningCollector(List<string> warnings)
            {
                _warnings = warnings;
            }

            public ILogger CreateLogger(string categoryName) => new Collector(_warnings);

            public void Dispose()
            {
            }

            private sealed class Collector : ILogger
            {
                private readonly List<string> _warnings;

                public Collector(List<string> warnings)
                {
                    _warnings = warnings;
                }

                public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

                public bool IsEnabled(LogLevel logLevel) => true;

                public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                {
                    if (logLevel == LogLevel.Warning)
                    {
                        lock (_warnings)
                        {
                            _warnings.Add(formatter(state, exception));
                        }
                    }
                }
            }
        }
    }

    public class MissingCloudinaryStartupTests : IClassFixture<NoCloudinaryAppFactory>
    {
        private readonly NoCloudinaryAppFactory _factory;

        public MissingCloudinaryStartupTests(NoCloudinaryAppFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task App_StartsAndLogsWarning()
        {
            HttpResponseMessage response = await _factory.CreateClient().GetAsync("/");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            lock (_factory.Warnings)
            {
                Assert.Contains(Messages.Configuration.CloudinaryNotConfiguredMessage, _factory.Warnings);
            }
        }
    }

    public class AppIntegrationTests : IClassFixture<AppFactory>
    {
        private readonly AppFactory _factory;

        public AppIntegrationTests(AppFactory factory)
        {
            _factory = factory;
        }

        private HttpClient NewClient()
        {
            return _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        }

        private static string AntiForgeryToken(string html)
        {
            Match match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*?value=\"([^\"]+)\"");
            Assert.True(match.Success, "The page has no anti-forgery token.");
            return match.Groups[1].Value;
        }

        private static async Task SignInAsync(HttpClient client, string email, string password)
        {
            string page = await client.GetStringAsync("/Identity/Account/Login");

            HttpResponseMessage response = await client.PostAsync("/Identity/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Email"] = email,
                ["Input.Password"] = password,
                ["Input.RememberMe"] = "false",
                ["__RequestVerificationToken"] = AntiForgeryToken(page)
            }));

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        [Theory]
        [InlineData("/")]
        [InlineData("/Home/About")]
        [InlineData("/Properties")]
        [InlineData("/Agents")]
        [InlineData("/Locations")]
        [InlineData("/Identity/Account/Login")]
        [InlineData("/Identity/Account/Register")]
        [InlineData("/Identity/Account/RegisterAgent")]
        public async Task PublicPages_Render(string url)
        {
            HttpResponseMessage response = await NewClient().GetAsync(url);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task Responses_HaveContentSecurityPolicy()
        {
            HttpResponseMessage response = await NewClient().GetAsync("/");

            Assert.Contains("default-src 'self'", response.Headers.GetValues("Content-Security-Policy").Single());
        }

        [Fact]
        public async Task Responses_HaveFramingAndSniffingHeaders()
        {
            HttpResponseMessage response = await NewClient().GetAsync("/");

            Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
            Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        }

        [Fact]
        public async Task UnknownUrl_Gives404()
        {
            HttpResponseMessage response = await NewClient().GetAsync("/this/does/not/exist");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.True(response.Headers.Contains("Content-Security-Policy"));
        }

        [Fact]
        public async Task SeededAgents_ShowInList()
        {
            string agents = await NewClient().GetStringAsync("/Agents");

            Assert.Contains("Agent", agents);
        }

        [Fact]
        public async Task SeededProperties_ListHasNoErrors()
        {
            string properties = await NewClient().GetStringAsync("/Properties");

            Assert.DoesNotContain("Exception", properties);
        }

        [Fact]
        public async Task BackwardsPriceRange_Renders()
        {
            HttpResponseMessage response = await NewClient().GetAsync("/Properties?MinPrice=250000&MaxPrice=90000");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Theory]
        [InlineData("/Properties/Create")]
        [InlineData("/Favorites")]
        [InlineData("/Admin/Dashboard")]
        [InlineData("/Admin/Users")]
        [InlineData("/Agents/Create")]
        [InlineData("/Locations/Create")]
        [InlineData("/Identity/Account/Manage")]
        [InlineData("/Identity/Account/Manage/ChangePassword")]
        public async Task SignedOut_RedirectsToLogin(string url)
        {
            HttpResponseMessage response = await NewClient().GetAsync(url);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains("/Identity/Account/Login", response.Headers.Location!.ToString());
        }

        [Theory]
        [InlineData("/Identity/Account/Manage/Email")]
        [InlineData("/Identity/Account/Manage/TwoFactorAuthentication")]
        [InlineData("/Identity/Account/Manage/ExternalLogins")]
        [InlineData("/Identity/Account/Manage/SetPassword")]
        [InlineData("/Identity/Account/ConfirmEmailChange")]
        public async Task HiddenAccountPages_NotFound(string url)
        {
            HttpClient client = NewClient();
            await SignInAsync(client, _factory.UserEmail, _factory.UserPassword);

            HttpResponseMessage response = await client.GetAsync(url);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task WrongPassword_NoSignIn()
        {
            HttpClient client = NewClient();
            string page = await client.GetStringAsync("/Identity/Account/Login");

            HttpResponseMessage response = await client.PostAsync("/Identity/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Email"] = _factory.UserEmail,
                ["Input.Password"] = "Sofia2020!",
                ["__RequestVerificationToken"] = AntiForgeryToken(page)
            }));

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("Invalid login attempt", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task PostWithoutToken_Rejected()
        {
            HttpResponseMessage response = await NewClient().PostAsync("/Identity/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Email"] = _factory.UserEmail,
                ["Input.Password"] = _factory.UserPassword
            }));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Theory]
        [InlineData("/Admin/Dashboard")]
        [InlineData("/Admin/Users")]
        [InlineData("/Agents/Create")]
        [InlineData("/Locations/Create")]
        [InlineData("/Identity/Account/Manage")]
        [InlineData("/Identity/Account/Manage/ChangePassword")]
        [InlineData("/Identity/Account/Manage/PersonalData")]
        [InlineData("/Properties/Create")]
        [InlineData("/Favorites")]
        public async Task Admin_CanOpenPages(string url)
        {
            HttpClient client = NewClient();
            await SignInAsync(client, _factory.AdminEmail, _factory.AdminPassword);

            HttpResponseMessage response = await client.GetAsync(url);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Theory]
        [InlineData("/Admin/Dashboard")]
        [InlineData("/Admin/Users")]
        [InlineData("/Agents/Create")]
        [InlineData("/Locations/Create")]
        public async Task User_AccessDeniedOnAdminPages(string url)
        {
            HttpClient client = NewClient();
            await SignInAsync(client, _factory.UserEmail, _factory.UserPassword);

            HttpResponseMessage response = await client.GetAsync(url);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains("AccessDenied", response.Headers.Location!.ToString());
        }

        [Fact]
        public async Task User_StartListing_RedirectsToUpgrade()
        {
            HttpClient client = NewClient();
            await SignInAsync(client, _factory.UserEmail, _factory.UserPassword);

            HttpResponseMessage start = await client.GetAsync("/Properties/GetStartedListing");

            Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
            Assert.Contains("UpgradeToAgent", start.Headers.Location!.ToString());
        }

        [Fact]
        public async Task User_CanOpenUpgradePage()
        {
            HttpClient client = NewClient();
            await SignInAsync(client, _factory.UserEmail, _factory.UserPassword);

            HttpResponseMessage upgrade = await client.GetAsync("/Identity/Account/UpgradeToAgent");

            Assert.Equal(HttpStatusCode.OK, upgrade.StatusCode);
        }

        [Fact]
        public async Task Logout_EndsSession()
        {
            HttpClient client = NewClient();
            await SignInAsync(client, _factory.AdminEmail, _factory.AdminPassword);
            string page = await client.GetStringAsync("/");

            HttpResponseMessage logout = await client.PostAsync("/Identity/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = AntiForgeryToken(page)
            }));
            HttpResponseMessage after = await client.GetAsync("/Admin/Dashboard");

            Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
            Assert.Contains("/Identity/Account/Login", after.Headers.Location!.ToString());
        }
    }

    public class ProductionStartupTests : IClassFixture<ProductionAppFactory>
    {
        private readonly ProductionAppFactory _factory;

        public ProductionStartupTests(ProductionAppFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task App_StartsInProduction()
        {
            HttpClient client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

            HttpResponseMessage response = await client.GetAsync("/");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True(response.Headers.Contains("Content-Security-Policy"));
        }
    }
}
