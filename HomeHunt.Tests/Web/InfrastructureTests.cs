using System.Security.Claims;
using HomeHunt.Authorization;
using HomeHunt.Common;
using HomeHunt.Extensions;
using HomeHunt.Security;
using HomeHunt.Service.Data.Favorites;
using HomeHunt.TagHelpers;
using HomeHunt.Tests.TestSupport;
using HomeHunt.Validation;
using HomeHunt.ViewComponents;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;

namespace HomeHunt.Tests.Web
{
    public class ImageFileValidatorTests
    {
        private static readonly byte[] Jpeg = { 0xFF, 0xD8, 0xFF, 0xE0 };
        private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A };
        private static readonly byte[] Gif = { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 };
        private static readonly byte[] Webp = { 0x52, 0x49, 0x46, 0x46, 0x01, 0x02, 0x03, 0x04, 0x57, 0x45, 0x42, 0x50 };

        [Theory]
        [InlineData("living-room.jpg")]
        [InlineData("BALCONY.JPEG")]
        public async Task Validate_Jpeg(string name)
        {
            Assert.Empty(await ImageFileValidator.ValidateAsync(new[] { FormFiles.Create(name, Jpeg) }));
        }

        [Fact]
        public async Task Validate_PngGifWebp()
        {
            List<string> errors = await ImageFileValidator.ValidateAsync(new[]
            {
                FormFiles.Create("floor-plan.png", Png),
                FormFiles.Create("agent-promo.gif", Gif),
                FormFiles.Create("kitchen.webp", Webp)
            });

            Assert.Empty(errors);
        }

        [Fact]
        public async Task Validate_NoFiles()
        {
            Assert.Empty(await ImageFileValidator.ValidateAsync(Array.Empty<IFormFile>()));
        }

        [Fact]
        public async Task Validate_TooLarge()
        {
            List<string> errors = await ImageFileValidator.ValidateAsync(new[]
            {
                FormFiles.WithLength("panorama-sofia.jpg", Jpeg, ValidationConstants.Property.MaxImageSizeInBytes + 1)
            });

            Assert.Equal(string.Format(Messages.Property.ImageTooLargeMessage, "panorama-sofia.jpg", ValidationConstants.Property.MaxImageSizeInMegabytes), Assert.Single(errors));
        }

        [Fact]
        public async Task Validate_ExactlyAtLimit()
        {
            Assert.Empty(await ImageFileValidator.ValidateAsync(new[]
            {
                FormFiles.WithLength("bedroom-2.jpg", Jpeg, ValidationConstants.Property.MaxImageSizeInBytes)
            }));
        }

        [Fact]
        public async Task Validate_WrongExtension()
        {
            List<string> errors = await ImageFileValidator.ValidateAsync(new[] { FormFiles.Create("contract-notes.txt", Jpeg) });

            Assert.Equal(string.Format(Messages.Property.ImageTypeInvalidMessage, "contract-notes.txt"), Assert.Single(errors));
        }

        [Fact]
        public async Task Validate_FakeImage()
        {
            List<string> errors = await ImageFileValidator.ValidateAsync(new[] { FormFiles.Create("facade.jpg", new byte[] { 0x4D, 0x5A, 0x90, 0x00 }) });

            Assert.Single(errors);
        }

        [Fact]
        public async Task Validate_TooShort()
        {
            Assert.Single(await ImageFileValidator.ValidateAsync(new[] { FormFiles.Create("thumbnail.png", new byte[] { 0x89, 0x50 }) }));
            Assert.Single(await ImageFileValidator.ValidateAsync(new[] { FormFiles.Create("yard.jpg", Array.Empty<byte>()) }));
        }

        [Fact]
        public async Task Validate_RiffNotWebp()
        {
            byte[] wav = { 0x52, 0x49, 0x46, 0x46, 0x01, 0x02, 0x03, 0x04, 0x57, 0x41, 0x56, 0x45 };

            Assert.Single(await ImageFileValidator.ValidateAsync(new[] { FormFiles.Create("voice-message.webp", wav) }));
        }

        [Fact]
        public async Task Validate_OnlyFileName()
        {
            List<string> errors = await ImageFileValidator.ValidateAsync(new[] { FormFiles.Create(@"C:\Users\Ivan\secret-photos\installer.exe", Jpeg) });

            Assert.Contains("\"installer.exe\"", Assert.Single(errors));
            Assert.DoesNotContain("secret", errors[0]);
        }

        [Fact]
        public async Task Validate_ErrorPerFile()
        {
            List<string> errors = await ImageFileValidator.ValidateAsync(new[]
            {
                FormFiles.Create("entrance.jpg", Jpeg),
                FormFiles.Create("price-list.txt", Jpeg),
                FormFiles.Create("notes.txt", Jpeg)
            });

            Assert.Equal(2, errors.Count);
        }
    }

    public class ClaimsPrincipalExtensionsTests
    {
        [Fact]
        public void IsSignedIn_NeedsAuthenticatedIdentity()
        {
            Assert.True(WebTestSupport.User().IsSignedIn());
            Assert.False(WebTestSupport.Anonymous().IsSignedIn());
            Assert.False(new ClaimsPrincipal().IsSignedIn());
        }

        [Theory]
        [InlineData(Roles.Administrator, true, false, Roles.Administrator)]
        [InlineData(Roles.Agent, false, true, Roles.Agent)]
        [InlineData(Roles.User, false, false, Roles.User)]
        public void RoleHelpers_ReadClaims(string role, bool isAdmin, bool isAgent, string expectedRole)
        {
            ClaimsPrincipal user = WebTestSupport.User(roles: role);

            Assert.Equal(isAdmin, user.IsAdmin());
            Assert.Equal(isAgent, user.IsAgent());
            Assert.Equal(expectedRole, user.GetRole());
        }

        [Fact]
        public void GetRole_Priority()
        {
            Assert.Equal(Roles.Administrator, WebTestSupport.User(roles: new[] { Roles.Agent, Roles.Administrator }).GetRole());
            Assert.Equal(Roles.Agent, WebTestSupport.User(roles: new[] { Roles.User, Roles.Agent }).GetRole());
            Assert.Equal(Roles.User, WebTestSupport.Anonymous().GetRole());
        }
    }

    public class PropertyOwnerHandlerTests
    {
        private const string AdminId = "0d4f8a12-6b3e-4c71-b2a9-5e8c1f7d3a40";
        private const string AgentId = "7a19c3e5-92d4-4f06-8b1c-d3e6a5f20b84";
        private const string OtherAgentId = "a5e07b3c-1d68-49f2-9c4e-6f2b8d1a7c93";
        private const string PlainUserId = "5c8d2f90-3e7a-4b14-a6d5-0b9e4c1f8a27";

        private static async Task<bool> Succeeds(ClaimsPrincipal user, string ownerUserId)
        {
            PropertyOwnerRequirement requirement = new PropertyOwnerRequirement();
            AuthorizationHandlerContext context = new AuthorizationHandlerContext(new[] { requirement }, user, ownerUserId);

            await new PropertyOwnerHandler().HandleAsync(context);

            return context.HasSucceeded;
        }

        [Fact]
        public async Task Handle_Admin()
        {
            Assert.True(await Succeeds(WebTestSupport.User(AdminId, roles: Roles.Administrator), OtherAgentId));
        }

        [Fact]
        public async Task Handle_OwnerAgent()
        {
            Assert.True(await Succeeds(WebTestSupport.User(AgentId, roles: Roles.Agent), AgentId));
        }

        [Fact]
        public async Task Handle_OtherAgent()
        {
            Assert.False(await Succeeds(WebTestSupport.User(AgentId, roles: Roles.Agent), OtherAgentId));
        }

        [Fact]
        public async Task Handle_UserNotAgent()
        {
            Assert.False(await Succeeds(WebTestSupport.User(PlainUserId, roles: Roles.User), PlainUserId));
        }

        [Fact]
        public async Task Handle_Anonymous()
        {
            Assert.False(await Succeeds(WebTestSupport.Anonymous(), AgentId));
        }

        [Fact]
        public async Task Handle_RealAuthService()
        {
            ServiceCollection services = new ServiceCollection();
            services.AddLogging();
            services.AddAuthorization(options => options.AddPolicy(Policies.CanModifyProperty, policy => policy.AddRequirements(new PropertyOwnerRequirement())));
            services.AddSingleton<IAuthorizationHandler, PropertyOwnerHandler>();
            IAuthorizationService authorization = services.BuildServiceProvider().GetRequiredService<IAuthorizationService>();

            Assert.True((await authorization.AuthorizeAsync(WebTestSupport.User(AgentId, roles: Roles.Agent), AgentId, Policies.CanModifyProperty)).Succeeded);
            Assert.False((await authorization.AuthorizeAsync(WebTestSupport.User(OtherAgentId, roles: Roles.Agent), AgentId, Policies.CanModifyProperty)).Succeeded);
        }
    }

    public class SecurityTests
    {
        [Fact]
        public async Task SecurityHeaders_CallsNextMiddleware()
        {
            DefaultHttpContext context = new DefaultHttpContext();
            bool nextRan = false;
            RequestDelegate pipeline = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider())
                .UseSecurityHeaders()
                .Use(async (ctx, next) =>
                {
                    nextRan = true;
                    await next();
                })
                .Build();

            await pipeline(context);

            Assert.True(nextRan);
        }

        [Fact]
        public async Task SecurityHeaders_AreAdded()
        {
            DefaultHttpContext context = new DefaultHttpContext();
            RequestDelegate pipeline = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider())
                .UseSecurityHeaders()
                .Build();

            await pipeline(context);

            IHeaderDictionary headers = context.Response.Headers;
            Assert.Contains("default-src 'self'", headers["Content-Security-Policy"].ToString());
            Assert.Contains("frame-ancestors 'none'", headers["Content-Security-Policy"].ToString());
            Assert.Contains("object-src 'none'", headers["Content-Security-Policy"].ToString());
            Assert.Equal("nosniff", headers["X-Content-Type-Options"]);
            Assert.Equal("DENY", headers["X-Frame-Options"]);
            Assert.Equal("strict-origin-when-cross-origin", headers["Referrer-Policy"]);
            Assert.Contains("camera=()", headers["Permissions-Policy"].ToString());
        }

        private static IList<IPageConvention> Conventions()
        {
            ServiceCollection services = new ServiceCollection();
            services.DisableUnusedIdentityPages();

            return services.BuildServiceProvider().GetRequiredService<IOptions<RazorPagesOptions>>().Value.Conventions;
        }

        private static PageRouteModel Route(string viewEnginePath, string area)
        {
            PageRouteModel model = new PageRouteModel("/Areas/" + area + "/Pages" + viewEnginePath + ".cshtml", viewEnginePath, area);
            model.Selectors.Add(new SelectorModel { AttributeRouteModel = new AttributeRouteModel { Template = viewEnginePath.TrimStart('/') } });

            foreach (IPageRouteModelConvention convention in Conventions().OfType<IPageRouteModelConvention>())
            {
                convention.Apply(model);
            }

            return model;
        }

        [Theory]
        [InlineData("/Account/Manage/Email")]
        [InlineData("/Account/ConfirmEmailChange")]
        [InlineData("/Account/Manage/ExternalLogins")]
        [InlineData("/Account/Manage/SetPassword")]
        [InlineData("/Account/Manage/TwoFactorAuthentication")]
        [InlineData("/Account/Manage/EnableAuthenticator")]
        [InlineData("/Account/Manage/ResetAuthenticator")]
        [InlineData("/Account/Manage/Disable2fa")]
        [InlineData("/Account/Manage/GenerateRecoveryCodes")]
        [InlineData("/Account/Manage/ShowRecoveryCodes")]
        public void Routes_UnfinishedPagesRemoved(string page)
        {
            Assert.Empty(Route(page, Routes.IdentityArea).Selectors);
        }

        [Theory]
        [InlineData("/Account/Manage/ChangePassword")]
        [InlineData("/Account/Manage/Index")]
        [InlineData("/Account/Login")]
        public void Routes_WorkingPagesKept(string page)
        {
            Assert.Single(Route(page, Routes.IdentityArea).Selectors);
        }

        [Fact]
        public void Routes_OtherAreaUntouched()
        {
            Assert.Single(Route("/Account/Manage/Email", "SomethingElse").Selectors);
        }

        [Fact]
        public void Routes_IgnoresCase()
        {
            Assert.Empty(Route("/account/manage/EMAIL", Routes.IdentityArea).Selectors);
        }
    }

    public class TagHelperTests
    {
        private const string OwnerId = "d63b9e08-4a25-4f7c-81d0-c2e5a7b39f16";

        private static (TagHelperContext Context, TagHelperOutput Output) Tag()
        {
            TagHelperContext context = new TagHelperContext("a", new TagHelperAttributeList(), new Dictionary<object, object>(), "id");
            TagHelperOutput output = new TagHelperOutput("a", new TagHelperAttributeList(), (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
            output.Content.SetContent("Edit");

            return (context, output);
        }

        private static ViewContext ViewContextFor(ClaimsPrincipal user)
        {
            return new ViewContext { HttpContext = WebTestSupport.HttpContext(user) };
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task PolicyTagHelper_ShowsWhenAllowed(bool allowed)
        {
            Mock<IAuthorizationService> authorization = new Mock<IAuthorizationService>();
            authorization.Setup(a => a.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object?>(), Policies.CanManageAgents))
                .ReturnsAsync(allowed ? AuthorizationResult.Success() : AuthorizationResult.Failed());
            PolicyTagHelper helper = new PolicyTagHelper(authorization.Object)
            {
                Policy = Policies.CanManageAgents,
                ViewContext = ViewContextFor(WebTestSupport.User(roles: Roles.Administrator))
            };
            (TagHelperContext context, TagHelperOutput output) = Tag();

            await helper.ProcessAsync(context, output);

            Assert.Equal(allowed ? "a" : null, output.TagName);
            Assert.Equal(allowed ? "Edit" : string.Empty, output.Content.GetContent());
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task CanModifyTagHelper_ChecksOwner(bool allowed)
        {
            Mock<IAuthorizationService> authorization = new Mock<IAuthorizationService>();
            authorization.Setup(a => a.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), OwnerId, Policies.CanModifyProperty))
                .ReturnsAsync(allowed ? AuthorizationResult.Success() : AuthorizationResult.Failed());
            CanModifyPropertyTagHelper helper = new CanModifyPropertyTagHelper(authorization.Object)
            {
                OwnerUserId = OwnerId,
                ViewContext = ViewContextFor(WebTestSupport.User(roles: Roles.Agent))
            };
            (TagHelperContext context, TagHelperOutput output) = Tag();

            await helper.ProcessAsync(context, output);

            Assert.Equal(allowed ? "a" : null, output.TagName);
            authorization.Verify(a => a.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), OwnerId, Policies.CanModifyProperty), Times.Once);
        }
    }

    public class FavoriteButtonViewComponentTests
    {
        private const string UserId = "9b2e6d41-f8a3-4c05-b7e1-3d5a0c8f2e67";

        private readonly Mock<IFavoriteService> _favorites = new Mock<IFavoriteService>();

        private FavoriteButtonViewComponent Create(ClaimsPrincipal user, out DefaultHttpContext httpContext, string path = "/Properties", string query = "?page=2")
        {
            httpContext = WebTestSupport.HttpContext(user);
            httpContext.Request.Path = path;
            httpContext.Request.QueryString = new QueryString(query);

            ViewContext viewContext = new ViewContext
            {
                HttpContext = httpContext,
                ViewData = new ViewDataDictionary(new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(), new ModelStateDictionary())
            };

            return new FavoriteButtonViewComponent(_favorites.Object)
            {
                ViewComponentContext = new ViewComponentContext { ViewContext = viewContext }
            };
        }

        private static FavoriteButtonViewModel ModelOf(IViewComponentResult result)
        {
            return Assert.IsType<FavoriteButtonViewModel>(Assert.IsType<ViewViewComponentResult>(result).ViewData!.Model);
        }

        [Fact]
        public async Task Invoke_Anonymous()
        {
            FavoriteButtonViewComponent component = Create(WebTestSupport.Anonymous(), out _);

            FavoriteButtonViewModel model = ModelOf(await component.InvokeAsync(5));

            Assert.False(model.IsAuthenticated);
            Assert.False(model.IsFavorite);
            Assert.Equal(5, model.PropertyId);
            Assert.Equal("/Properties?page=2", model.ReturnUrl);
            _favorites.Verify(f => f.GetFavoritePropertyIdsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Invoke_SignedIn()
        {
            _favorites.Setup(f => f.GetFavoritePropertyIdsAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<int> { 5 });
            FavoriteButtonViewComponent component = Create(WebTestSupport.User(UserId), out _);

            Assert.True(ModelOf(await component.InvokeAsync(5)).IsFavorite);
            Assert.False(ModelOf(await component.InvokeAsync(6)).IsFavorite);
            Assert.True(ModelOf(await component.InvokeAsync(5)).IsAuthenticated);
        }

        [Fact]
        public async Task Invoke_LoadsFavoritesOnce()
        {
            _favorites.Setup(f => f.GetFavoritePropertyIdsAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<int> { 1, 2 });
            FavoriteButtonViewComponent component = Create(WebTestSupport.User(UserId), out _);

            for (int id = 1; id <= 9; id++)
            {
                await component.InvokeAsync(id);
            }

            _favorites.Verify(f => f.GetFavoritePropertyIdsAsync(UserId, It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
