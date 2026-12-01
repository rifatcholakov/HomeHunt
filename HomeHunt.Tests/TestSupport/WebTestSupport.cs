using System.Security.Claims;
using AutoMapper;
using HomeHunt.Mapping;
using HomeHunt.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace HomeHunt.Tests.TestSupport
{
    public static class WebTestSupport
    {
        private static readonly Lazy<ServiceProvider> MapperProvider = new Lazy<ServiceProvider>(() =>
            new ServiceCollection()
                .AddLogging()
                .AddAutoMapper(options => { }, typeof(AgentViewModelProfile).Assembly, typeof(PropertyService).Assembly)
                .BuildServiceProvider());

        public static IMapper Mapper => MapperProvider.Value.GetRequiredService<IMapper>();

        public static IConfigurationProvider MapperConfiguration => MapperProvider.Value.GetRequiredService<IConfigurationProvider>();

        public static ClaimsPrincipal User(string? userId = "6f1c2d4e-8a3b-4c57-9e10-2b7d5a91c3f8", string? email = "georgi.dimitrov@gmail.com", params string[] roles)
        {
            List<Claim> claims = new List<Claim>();

            if (userId != null)
            {
                claims.Add(new Claim(ClaimTypes.NameIdentifier, userId));
            }

            if (email != null)
            {
                claims.Add(new Claim(ClaimTypes.Name, email));
            }

            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

            return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        }

        public static ClaimsPrincipal Anonymous()
        {
            return new ClaimsPrincipal(new ClaimsIdentity());
        }

        public static DefaultHttpContext HttpContext(ClaimsPrincipal? user = null)
        {
            return new DefaultHttpContext { User = user ?? Anonymous() };
        }

        public static IUrlHelper LocalUrlHelper()
        {
            Mock<IUrlHelper> url = new Mock<IUrlHelper>();
            url.Setup(u => u.IsLocalUrl(It.IsAny<string?>()))
                .Returns((string? value) => !string.IsNullOrEmpty(value) && value.StartsWith('/') && !value.StartsWith("//"));
            url.Setup(u => u.Content(It.IsAny<string?>())).Returns((string? value) => value?.Replace("~/", "/") ?? string.Empty);
            url.Setup(u => u.RouteUrl(It.IsAny<UrlRouteContext>())).Returns("https://localhost/Identity/Account/Link");
            url.SetupGet(u => u.ActionContext).Returns(new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()));

            return url.Object;
        }

        public static TempDataDictionary TempData(HttpContext httpContext)
        {
            return new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
        }

        public static T WithContext<T>(this T controller, ClaimsPrincipal? user = null) where T : Controller
        {
            DefaultHttpContext httpContext = HttpContext(user);

            controller.ControllerContext = new ControllerContext(new ActionContext(httpContext, new RouteData(), new ControllerActionDescriptor()));
            controller.TempData = TempData(httpContext);
            controller.Url = LocalUrlHelper();

            return controller;
        }

        public static T WithPageContext<T>(this T page, ClaimsPrincipal? user, out DefaultHttpContext httpContext) where T : PageModel
        {
            httpContext = HttpContext(user);

            page.PageContext = new PageContext(new ActionContext(httpContext, new RouteData(), new PageActionDescriptor(), new ModelStateDictionary()));
            page.TempData = TempData(httpContext);
            page.Url = LocalUrlHelper();

            return page;
        }

        public static T WithPageContext<T>(this T page, ClaimsPrincipal? user = null) where T : PageModel
        {
            return page.WithPageContext(user, out DefaultHttpContext _);
        }

        public static Mock<Microsoft.AspNetCore.Identity.SignInManager<Microsoft.AspNetCore.Identity.IdentityUser>> SignInManager(
            Mock<Microsoft.AspNetCore.Identity.UserManager<Microsoft.AspNetCore.Identity.IdentityUser>> userManager)
        {
            return new Mock<Microsoft.AspNetCore.Identity.SignInManager<Microsoft.AspNetCore.Identity.IdentityUser>>(
                userManager.Object,
                Mock.Of<IHttpContextAccessor>(),
                Mock.Of<Microsoft.AspNetCore.Identity.IUserClaimsPrincipalFactory<Microsoft.AspNetCore.Identity.IdentityUser>>(),
                null!, null!, null!, null!);
        }
    }
}
