using System.Security.Claims;
using HomeHunt.Areas.Identity.Pages.Account;
using HomeHunt.Common;
using HomeHunt.Tests.TestSupport;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace HomeHunt.Tests.Web
{
    public class LoginPageTests
    {
        private const string Email = "ivan.petrov@gmail.com";
        private const string Password = "Summer2026!";

        private readonly Mock<UserManager<IdentityUser>> _userManager = IdentityMocks.UserManager();
        private readonly Mock<SignInManager<IdentityUser>> _signInManager;
        private readonly Mock<IAuthenticationService> _authentication = new Mock<IAuthenticationService>();

        public LoginPageTests()
        {
            _signInManager = WebTestSupport.SignInManager(_userManager);
            _signInManager.Setup(s => s.GetExternalAuthenticationSchemesAsync()).ReturnsAsync(new List<AuthenticationScheme>());
        }

        private LoginModel Create()
        {
            LoginModel page = new LoginModel(_signInManager.Object, NullLogger<LoginModel>.Instance)
                .WithPageContext(WebTestSupport.Anonymous(), out DefaultHttpContext httpContext);
            httpContext.RequestServices = new ServiceCollection().AddSingleton(_authentication.Object).BuildServiceProvider();
            page.Input = new LoginModel.InputModel { Email = Email, Password = Password, RememberMe = true };

            return page;
        }

        [Fact]
        public async Task OnGet_ClearsExternalCookie()
        {
            LoginModel page = Create();

            await page.OnGetAsync();

            Assert.Equal("/", page.ReturnUrl);
            Assert.Empty(page.ExternalLogins);
            _authentication.Verify(
                a => a.SignOutAsync(It.IsAny<HttpContext>(), IdentityConstants.ExternalScheme, It.IsAny<AuthenticationProperties?>()),
                Times.Once);
        }

        [Fact]
        public async Task OnGet_KeepsReturnUrl()
        {
            LoginModel page = Create();
            page.ErrorMessage = "Error loading external login information.";

            await page.OnGetAsync("/Properties?page=2");

            Assert.Equal("/Properties?page=2", page.ReturnUrl);
            Assert.Equal("Error loading external login information.", page.ModelState[string.Empty]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task OnPost_InvalidModel_NoSignIn()
        {
            LoginModel page = Create();
            page.ModelState.AddModelError("Input.Email", "The Email field is required.");

            Assert.IsType<PageResult>(await page.OnPostAsync());

            _signInManager.Verify(
                s => s.PasswordSignInAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<bool>()),
                Times.Never);
        }

        [Fact]
        public async Task OnPost_Success_RedirectsToReturnUrl()
        {
            LoginModel page = Create();
            _signInManager.Setup(s => s.PasswordSignInAsync(Email, Password, true, true)).ReturnsAsync(SignInResult.Success);

            LocalRedirectResult result = Assert.IsType<LocalRedirectResult>(await page.OnPostAsync("/Favorites"));

            Assert.Equal("/Favorites", result.Url);
        }

        [Fact]
        public async Task OnPost_Success_NoReturnUrl()
        {
            LoginModel page = Create();
            _signInManager.Setup(s => s.PasswordSignInAsync(Email, Password, true, true)).ReturnsAsync(SignInResult.Success);

            LocalRedirectResult result = Assert.IsType<LocalRedirectResult>(await page.OnPostAsync());

            Assert.Equal("/", result.Url);
        }

        [Fact]
        public async Task OnPost_WrongPassword_CountsForLockout()
        {
            LoginModel page = Create();
            _signInManager.Setup(s => s.PasswordSignInAsync(Email, Password, true, true)).ReturnsAsync(SignInResult.Failed);

            Assert.IsType<PageResult>(await page.OnPostAsync());

            Assert.Equal("Invalid login attempt.", page.ModelState[string.Empty]!.Errors[0].ErrorMessage);
            _signInManager.Verify(
                s => s.PasswordSignInAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), true),
                Times.Once);
        }

        [Fact]
        public async Task OnPost_LockedOut_GoesToLockout()
        {
            LoginModel page = Create();
            _signInManager.Setup(s => s.PasswordSignInAsync(Email, Password, true, true)).ReturnsAsync(SignInResult.LockedOut);

            RedirectToPageResult result = Assert.IsType<RedirectToPageResult>(await page.OnPostAsync());

            Assert.Equal("./Lockout", result.PageName);
        }

        [Fact]
        public async Task OnPost_TwoFactor_GoesTo2faPage()
        {
            LoginModel page = Create();
            _signInManager.Setup(s => s.PasswordSignInAsync(Email, Password, true, true)).ReturnsAsync(SignInResult.TwoFactorRequired);

            RedirectToPageResult result = Assert.IsType<RedirectToPageResult>(await page.OnPostAsync("/Agents"));

            Assert.Equal("./LoginWith2fa", result.PageName);
        }
    }

    public class LogoutAndSimplePagesTests
    {
        [Fact]
        public async Task Logout_LocalReturnUrl()
        {
            Mock<UserManager<IdentityUser>> userManager = IdentityMocks.UserManager();
            Mock<SignInManager<IdentityUser>> signIn = WebTestSupport.SignInManager(userManager);
            LogoutModel page = new LogoutModel(signIn.Object, NullLogger<LogoutModel>.Instance)
                .WithPageContext(WebTestSupport.User());

            LocalRedirectResult result = Assert.IsType<LocalRedirectResult>(await page.OnPost("/Properties?page=3"));

            Assert.Equal("/Properties?page=3", result.Url);
            signIn.Verify(s => s.SignOutAsync(), Times.Once);
        }

        [Fact]
        public async Task Logout_NoReturnUrl()
        {
            Mock<UserManager<IdentityUser>> userManager = IdentityMocks.UserManager();
            Mock<SignInManager<IdentityUser>> signIn = WebTestSupport.SignInManager(userManager);
            LogoutModel page = new LogoutModel(signIn.Object, NullLogger<LogoutModel>.Instance)
                .WithPageContext(WebTestSupport.User());

            Assert.IsType<RedirectToPageResult>(await page.OnPost());

            signIn.Verify(s => s.SignOutAsync(), Times.Once);
        }

        [Fact]
        public void SimplePages_AllowAnonymous()
        {
            new AccessDeniedModel().OnGet();
            new LockoutModel().OnGet();

            Assert.NotEmpty(typeof(LockoutModel).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute), false));
        }
    }

    public class RegisterPageTests
    {
        private const string Email = "maria.g@abv.bg";
        private const string Password = "Plovdiv#1984";

        private readonly Mock<UserManager<IdentityUser>> _userManager = IdentityMocks.UserManager();
        private readonly Mock<SignInManager<IdentityUser>> _signInManager;
        private readonly Mock<IUserStore<IdentityUser>> _store = new Mock<IUserStore<IdentityUser>>();
        private readonly Mock<IUserEmailStore<IdentityUser>> _emailStore;
        private readonly Mock<IEmailSender> _emailSender = new Mock<IEmailSender>();

        public RegisterPageTests()
        {
            _signInManager = WebTestSupport.SignInManager(_userManager);
            _signInManager.Setup(s => s.GetExternalAuthenticationSchemesAsync()).ReturnsAsync(new List<AuthenticationScheme>());
            _emailStore = _store.As<IUserEmailStore<IdentityUser>>();
            _userManager.SetupGet(u => u.SupportsUserEmail).Returns(true);
            _userManager.Setup(u => u.GetUserIdAsync(It.IsAny<IdentityUser>())).ReturnsAsync("5b1c0f6e-3a47-4d2e-9c58-e1f27a6b8d04");
            _userManager.Setup(u => u.GenerateEmailConfirmationTokenAsync(It.IsAny<IdentityUser>())).ReturnsAsync("CfDJ8Kq3Vn7xT2mZpL9wQe4rUaYb");
        }

        private RegisterModel Create()
        {
            RegisterModel page = new RegisterModel(_userManager.Object, _store.Object, _signInManager.Object, NullLogger<RegisterModel>.Instance, _emailSender.Object)
                .WithPageContext(WebTestSupport.Anonymous());
            page.Input = new RegisterModel.InputModel { Email = Email, Password = Password, ConfirmPassword = Password };

            return page;
        }

        private void SetupCreateAndRoleSucceed()
        {
            _userManager.Setup(u => u.CreateAsync(It.IsAny<IdentityUser>(), Password)).ReturnsAsync(IdentityResult.Success);
            _userManager.Setup(u => u.AddToRoleAsync(It.IsAny<IdentityUser>(), Roles.User)).ReturnsAsync(IdentityResult.Success);
        }

        [Fact]
        public void Ctor_StoreWithoutEmailSupport_Throws()
        {
            _userManager.SetupGet(u => u.SupportsUserEmail).Returns(false);

            Assert.Throws<NotSupportedException>(() => Create());
        }

        [Fact]
        public async Task OnGet_KeepsReturnUrl()
        {
            RegisterModel page = Create();

            await page.OnGetAsync("/Properties?page=2");

            Assert.Equal("/Properties?page=2", page.ReturnUrl);
            Assert.Empty(page.ExternalLogins);
        }

        [Fact]
        public async Task OnPost_InvalidModel_NoCreate()
        {
            RegisterModel page = Create();
            page.ModelState.AddModelError("Input.Email", "The Email field is required.");

            Assert.IsType<PageResult>(await page.OnPostAsync());

            _userManager.Verify(u => u.CreateAsync(It.IsAny<IdentityUser>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task OnPost_CreateFails_ShowsErrors()
        {
            RegisterModel page = Create();
            _userManager.Setup(u => u.CreateAsync(It.IsAny<IdentityUser>(), Password))
                .ReturnsAsync(IdentityMocks.Failed("Passwords must have at least one non alphanumeric character."));

            Assert.IsType<PageResult>(await page.OnPostAsync());

            Assert.Equal("Passwords must have at least one non alphanumeric character.", page.ModelState[string.Empty]!.Errors[0].ErrorMessage);
            _userManager.Verify(u => u.AddToRoleAsync(It.IsAny<IdentityUser>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task OnPost_RoleFails_DeletesUser()
        {
            RegisterModel page = Create();
            _userManager.Setup(u => u.CreateAsync(It.IsAny<IdentityUser>(), Password)).ReturnsAsync(IdentityResult.Success);
            _userManager.Setup(u => u.AddToRoleAsync(It.IsAny<IdentityUser>(), Roles.User))
                .ReturnsAsync(IdentityMocks.Failed("Role User does not exist."));

            Assert.IsType<PageResult>(await page.OnPostAsync());

            Assert.Equal("Role User does not exist.", page.ModelState[string.Empty]!.Errors[0].ErrorMessage);
            _userManager.Verify(u => u.DeleteAsync(It.IsAny<IdentityUser>()), Times.Once);
            _signInManager.Verify(s => s.SignInAsync(It.IsAny<IdentityUser>(), It.IsAny<bool>(), It.IsAny<string?>()), Times.Never);
        }

        [Fact]
        public async Task OnPost_Success_SavesEmailAndRedirects()
        {
            RegisterModel page = Create();
            SetupCreateAndRoleSucceed();

            LocalRedirectResult result = Assert.IsType<LocalRedirectResult>(await page.OnPostAsync("/Properties?page=2"));

            Assert.Equal("/Properties?page=2", result.Url);
            _store.Verify(s => s.SetUserNameAsync(It.IsAny<IdentityUser>(), Email, It.IsAny<CancellationToken>()), Times.Once);
            _emailStore.Verify(s => s.SetEmailAsync(It.IsAny<IdentityUser>(), Email, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task OnPost_Success_SendsMailAndSignsIn()
        {
            RegisterModel page = Create();
            SetupCreateAndRoleSucceed();

            await page.OnPostAsync("/Properties?page=2");

            _emailSender.Verify(e => e.SendEmailAsync(Email, "Confirm your email", It.IsAny<string>()), Times.Once);
            _signInManager.Verify(s => s.SignInAsync(It.IsAny<IdentityUser>(), false, null), Times.Once);
        }

        [Fact]
        public async Task OnPost_NoReturnUrl_GoesHome()
        {
            RegisterModel page = Create();
            SetupCreateAndRoleSucceed();

            LocalRedirectResult result = Assert.IsType<LocalRedirectResult>(await page.OnPostAsync());

            Assert.Equal("/", result.Url);
        }

        [Fact]
        public async Task OnPost_RequireConfirmed_NoSignIn()
        {
            RegisterModel page = Create();
            _userManager.Object.Options.SignIn.RequireConfirmedAccount = true;
            SetupCreateAndRoleSucceed();

            RedirectToPageResult result = Assert.IsType<RedirectToPageResult>(await page.OnPostAsync());

            Assert.Equal("RegisterConfirmation", result.PageName);
            _signInManager.Verify(s => s.SignInAsync(It.IsAny<IdentityUser>(), It.IsAny<bool>(), It.IsAny<string?>()), Times.Never);
        }
    }
}
