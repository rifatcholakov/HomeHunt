using System.Security.Claims;
using System.Text.Json;
using HomeHunt.Areas.Identity.Pages.Account;
using HomeHunt.Areas.Identity.Pages.Account.Manage;
using HomeHunt.Common;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Agents;
using HomeHunt.Service.Data.Agents.Request;
using HomeHunt.Service.Data.Agents.Response;
using HomeHunt.Service.Data.Users;
using HomeHunt.Tests.TestSupport;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HomeHunt.Tests.Web
{
    public class RegisterAgentPageTests
    {
        private const string AgentEmail = "ivan.petrov@gmail.com";
        private const string AgentPhone = "+359888123456";
        private const string AgentPassword = "Summer2026!";

        private readonly Mock<IAgentService> _agents = new Mock<IAgentService>();
        private readonly Mock<UserManager<IdentityUser>> _userManager = IdentityMocks.UserManager();
        private readonly Mock<SignInManager<IdentityUser>> _signInManager;

        public RegisterAgentPageTests()
        {
            _signInManager = WebTestSupport.SignInManager(_userManager);
        }

        private RegisterAgentModel Create()
        {
            RegisterAgentModel page = new RegisterAgentModel(_agents.Object, _userManager.Object, _signInManager.Object, WebTestSupport.Mapper)
                .WithPageContext(WebTestSupport.Anonymous());
            page.Input = new AgentRegisterViewModel
            {
                FirstName = "Ivan",
                LastName = "Petrov",
                Email = AgentEmail,
                Phone = AgentPhone,
                Password = AgentPassword,
                ConfirmPassword = AgentPassword
            };

            return page;
        }

        [Fact]
        public void OnGet_SetsReturnUrl()
        {
            RegisterAgentModel page = Create();

            page.OnGet("/Properties");

            Assert.Equal("/Properties", page.ReturnUrl);
        }

        [Fact]
        public async Task OnPost_InvalidModel()
        {
            RegisterAgentModel page = Create();
            page.ModelState.AddModelError("Input.Email", "The Email field is required.");

            Assert.IsType<PageResult>(await page.OnPostAsync());

            _agents.Verify(a => a.CreateAgentAsync(It.IsAny<CreateAgentRequestData>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task OnPost_EmailAndPhoneTaken()
        {
            RegisterAgentModel page = Create();
            _agents.Setup(a => a.EmailExistsAsync(AgentEmail, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            _agents.Setup(a => a.PhoneExistsAsync(AgentPhone, 0, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            Assert.IsType<PageResult>(await page.OnPostAsync());

            Assert.Equal(Messages.Account.EmailTakenMessage, page.ModelState["Input.Email"]!.Errors[0].ErrorMessage);
            Assert.Equal(Messages.Agent.PhoneTakenMessage, page.ModelState["Input.Phone"]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task OnPost_ServiceFailure()
        {
            RegisterAgentModel page = Create();
            _agents.Setup(a => a.CreateAgentAsync(It.IsAny<CreateAgentRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Errors = new List<string> { "Password too weak" } });

            Assert.IsType<PageResult>(await page.OnPostAsync());

            Assert.Equal("Password too weak", page.ModelState[string.Empty]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task OnPost_Success_SignsIn()
        {
            RegisterAgentModel page = Create();
            IdentityUser user = new IdentityUser { Id = "b7e2c4f1-5d3a-4c8e-9f60-2a1d8e7b3c45", Email = AgentEmail };
            _agents.Setup(a => a.CreateAgentAsync(It.IsAny<CreateAgentRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });
            _userManager.Setup(u => u.FindByEmailAsync(AgentEmail)).ReturnsAsync(user);

            LocalRedirectResult result = Assert.IsType<LocalRedirectResult>(await page.OnPostAsync("/Properties/Create"));

            Assert.Equal("/Properties/Create", result.Url);
            _signInManager.Verify(s => s.SignInAsync(user, false, null), Times.Once);
        }

        [Fact]
        public async Task OnPost_Success_PassesFormDataToService()
        {
            RegisterAgentModel page = Create();
            _agents.Setup(a => a.CreateAgentAsync(It.IsAny<CreateAgentRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });
            _userManager.Setup(u => u.FindByEmailAsync(AgentEmail)).ReturnsAsync(new IdentityUser { Id = "b7e2c4f1-5d3a-4c8e-9f60-2a1d8e7b3c45", Email = AgentEmail });

            await page.OnPostAsync("/Properties/Create");

            _agents.Verify(a => a.CreateAgentAsync(It.Is<CreateAgentRequestData>(r => r.Email == AgentEmail && r.Password == AgentPassword), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task OnPost_NoReturnUrl()
        {
            RegisterAgentModel page = Create();
            _agents.Setup(a => a.CreateAgentAsync(It.IsAny<CreateAgentRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });
            _userManager.Setup(u => u.FindByEmailAsync(AgentEmail)).ReturnsAsync(new IdentityUser { Id = "b7e2c4f1-5d3a-4c8e-9f60-2a1d8e7b3c45" });

            LocalRedirectResult result = Assert.IsType<LocalRedirectResult>(await page.OnPostAsync());

            Assert.Equal("/", result.Url);
        }

        [Fact]
        public async Task OnPost_UserNotFound_RedirectsToLogin()
        {
            RegisterAgentModel page = Create();
            _agents.Setup(a => a.CreateAgentAsync(It.IsAny<CreateAgentRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            RedirectToPageResult result = Assert.IsType<RedirectToPageResult>(await page.OnPostAsync("/Properties/Details/12"));

            Assert.Equal("./Login", result.PageName);
            _signInManager.Verify(s => s.SignInAsync(It.IsAny<IdentityUser>(), It.IsAny<bool>(), It.IsAny<string?>()), Times.Never);
        }
    }

    public class UpgradeToAgentPageTests
    {
        private const string UserId = "3f6c1b2e-8a4d-4e57-9c1a-7b52d0e4f9a1";
        private const string UserEmail = "maria.g@abv.bg";
        private const string Phone = "+359877654321";

        private readonly Mock<IAgentService> _agents = new Mock<IAgentService>();
        private readonly Mock<IAuthorizationService> _authorization = new Mock<IAuthorizationService>();
        private readonly Mock<UserManager<IdentityUser>> _userManager = IdentityMocks.UserManager();
        private readonly Mock<SignInManager<IdentityUser>> _signInManager;

        public UpgradeToAgentPageTests()
        {
            _signInManager = WebTestSupport.SignInManager(_userManager);
        }

        private UpgradeToAgentModel Create(bool alreadyAgent = false)
        {
            _authorization.Setup(a => a.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object?>(), Policies.CanManageProperties))
                .ReturnsAsync(alreadyAgent ? AuthorizationResult.Success() : AuthorizationResult.Failed());

            UpgradeToAgentModel page = new UpgradeToAgentModel(_agents.Object, _authorization.Object, _userManager.Object, _signInManager.Object, WebTestSupport.Mapper)
                .WithPageContext(WebTestSupport.User(UserId, UserEmail, Roles.User));
            page.Input = new AgentUpgradeViewModel { FirstName = "Maria", LastName = "Georgieva", Phone = Phone };

            return page;
        }

        private static void AssertGoesToCreateProperty(IActionResult result)
        {
            RedirectToActionResult redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Create", redirect.ActionName);
            Assert.Equal(Routes.PropertiesController, redirect.ControllerName);
        }

        [Fact]
        public async Task OnGet_PlainUser_ShowsEmail()
        {
            UpgradeToAgentModel page = Create();

            Assert.IsType<PageResult>(await page.OnGetAsync());

            Assert.Equal(UserEmail, page.Email);
        }

        [Fact]
        public async Task OnGet_AlreadyAgent_Redirects()
        {
            AssertGoesToCreateProperty(await Create(alreadyAgent: true).OnGetAsync());
        }

        [Fact]
        public async Task OnPost_AlreadyAgent_NoUpgrade()
        {
            UpgradeToAgentModel page = Create(alreadyAgent: true);

            AssertGoesToCreateProperty(await page.OnPostAsync());

            _agents.Verify(a => a.UpgradeToAgentAsync(It.IsAny<UpgradeToAgentRequestData>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task OnPost_PhoneTaken()
        {
            UpgradeToAgentModel page = Create();
            _agents.Setup(a => a.PhoneExistsAsync(Phone, 0, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            Assert.IsType<PageResult>(await page.OnPostAsync());

            Assert.Equal(Messages.Agent.PhoneTakenMessage, page.ModelState["Input.Phone"]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task OnPost_IgnoresEmailError()
        {
            UpgradeToAgentModel page = Create();
            page.ModelState.AddModelError("Input.Email", "The Email field is required.");
            _agents.Setup(a => a.UpgradeToAgentAsync(It.IsAny<UpgradeToAgentRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            AssertGoesToCreateProperty(await page.OnPostAsync());
        }

        [Fact]
        public async Task OnPost_InvalidModel()
        {
            UpgradeToAgentModel page = Create();
            page.ModelState.AddModelError("Input.FirstName", "The First name field is required.");

            Assert.IsType<PageResult>(await page.OnPostAsync());
        }

        [Fact]
        public async Task OnPost_ServiceFailure()
        {
            UpgradeToAgentModel page = Create();
            _agents.Setup(a => a.UpgradeToAgentAsync(It.IsAny<UpgradeToAgentRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Errors = new List<string> { "Could not upgrade" } });

            Assert.IsType<PageResult>(await page.OnPostAsync());

            Assert.Equal("Could not upgrade", page.ModelState[string.Empty]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task OnPost_Success_RefreshesSignIn()
        {
            UpgradeToAgentModel page = Create();
            IdentityUser user = new IdentityUser { Id = UserId };
            _agents.Setup(a => a.UpgradeToAgentAsync(It.IsAny<UpgradeToAgentRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });
            _userManager.Setup(u => u.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);

            AssertGoesToCreateProperty(await page.OnPostAsync());

            _signInManager.Verify(s => s.RefreshSignInAsync(user), Times.Once);
            Assert.Equal(Messages.Account.UpgradedToAgentMessage, page.TempData[TempDataKeys.SuccessMessage]);
        }

        [Fact]
        public async Task OnPost_Success_PassesUserAndNameToService()
        {
            UpgradeToAgentModel page = Create();
            _agents.Setup(a => a.UpgradeToAgentAsync(It.IsAny<UpgradeToAgentRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });
            _userManager.Setup(u => u.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(new IdentityUser { Id = UserId });

            await page.OnPostAsync();

            _agents.Verify(a => a.UpgradeToAgentAsync(It.Is<UpgradeToAgentRequestData>(r => r.UserId == UserId && r.FirstName == "Maria"), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task OnPost_Success_UserNotReloaded()
        {
            UpgradeToAgentModel page = Create();
            _agents.Setup(a => a.UpgradeToAgentAsync(It.IsAny<UpgradeToAgentRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            AssertGoesToCreateProperty(await page.OnPostAsync());

            _signInManager.Verify(s => s.RefreshSignInAsync(It.IsAny<IdentityUser>()), Times.Never);
        }
    }

    public class ManageIndexPageTests
    {
        private const string AgentUserId = "c92d5e17-40b8-4f3a-a6d1-85e7f2b04c39";
        private const string AgentEmail = "georgi.dimitrov@abv.bg";
        private const string AgentPhone = "+359898445566";

        private readonly Mock<IAgentService> _agents = new Mock<IAgentService>();

        private IndexModel Create(ClaimsPrincipal? user = null)
        {
            IndexModel page = new IndexModel(_agents.Object, WebTestSupport.Mapper)
                .WithPageContext(user ?? WebTestSupport.User(AgentUserId, AgentEmail, Roles.Agent));
            page.Input = new AgentFormViewModel { FirstName = "Georgi", LastName = "Dimitrov", Phone = AgentPhone, AgencyName = "Imoti Plus" };

            return page;
        }

        private void HasAgentProfile(int id = 5)
        {
            _agents.Setup(a => a.GetAgentIdByUserIdAsync(AgentUserId, It.IsAny<CancellationToken>())).ReturnsAsync(id);
        }

        [Fact]
        public void AccountDetails_FromSignedInUser()
        {
            IndexModel page = Create();

            Assert.Equal(AgentEmail, page.Email);
            Assert.Equal(Roles.Agent, page.Role);
        }

        [Fact]
        public async Task OnGet_NonAgent()
        {
            IndexModel page = Create(WebTestSupport.User(AgentUserId, "petar.iliev@gmail.com", Roles.User));

            Assert.IsType<PageResult>(await page.OnGetAsync());

            Assert.False(page.IsAgent);
        }

        [Fact]
        public async Task OnGet_ProfileMissing()
        {
            HasAgentProfile();
            IndexModel page = Create();

            Assert.IsType<PageResult>(await page.OnGetAsync());

            Assert.False(page.IsAgent);
        }

        [Fact]
        public async Task OnGet_Agent_LoadsProfile()
        {
            HasAgentProfile();
            _agents.Setup(a => a.GetAgentForEditAsync(5, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetAgentForEditResponseData { Id = 5, FirstName = "Elena", LastName = "Stoyanova", Phone = "+359888000111" });
            IndexModel page = Create();

            Assert.IsType<PageResult>(await page.OnGetAsync());

            Assert.True(page.IsAgent);
            Assert.Equal("Elena", page.Input.FirstName);
        }

        [Fact]
        public async Task OnPost_NonAgent_Redirects()
        {
            IndexModel page = Create();

            Assert.IsType<RedirectToPageResult>(await page.OnPostAsync());
        }

        [Fact]
        public async Task OnPost_UsesAccountEmail()
        {
            HasAgentProfile();
            IndexModel page = Create();
            page.Input.Email = "hacker@evil.com";
            page.ModelState.AddModelError("Input.Email", "The Email field is not a valid e-mail address.");
            _agents.Setup(a => a.UpdateAgentAsync(5, It.IsAny<AgentProfileRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            await page.OnPostAsync();

            Assert.Equal(AgentEmail, page.Input.Email);
            Assert.Equal(5, page.Input.Id);
        }

        [Fact]
        public async Task OnPost_Success_RedirectsWithMessage()
        {
            HasAgentProfile();
            IndexModel page = Create();
            _agents.Setup(a => a.UpdateAgentAsync(5, It.IsAny<AgentProfileRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Succeeded = true });

            RedirectToPageResult result = Assert.IsType<RedirectToPageResult>(await page.OnPostAsync());

            Assert.Equal(Messages.Account.ProfileUpdatedMessage, page.TempData[TempDataKeys.SuccessMessage]);
            Assert.Null(result.PageName);
        }

        [Fact]
        public async Task OnPost_PhoneTaken()
        {
            HasAgentProfile();
            IndexModel page = Create();
            _agents.Setup(a => a.PhoneExistsAsync(AgentPhone, 5, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            Assert.IsType<PageResult>(await page.OnPostAsync());

            Assert.Equal(Messages.Agent.PhoneTakenMessage, page.ModelState["Input.Phone"]!.Errors[0].ErrorMessage);
            Assert.True(page.IsAgent);
        }

        [Fact]
        public async Task OnPost_InvalidModel()
        {
            HasAgentProfile();
            IndexModel page = Create();
            page.ModelState.AddModelError("Input.FirstName", "The First name field is required.");

            Assert.IsType<PageResult>(await page.OnPostAsync());

            _agents.Verify(a => a.UpdateAgentAsync(It.IsAny<int>(), It.IsAny<AgentProfileRequestData>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task OnPost_ProfileDeleted()
        {
            HasAgentProfile();
            IndexModel page = Create();
            _agents.Setup(a => a.UpdateAgentAsync(5, It.IsAny<AgentProfileRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { NotFound = true });

            Assert.IsType<RedirectToPageResult>(await page.OnPostAsync());
        }

        [Fact]
        public async Task OnPost_ServiceFailure()
        {
            HasAgentProfile();
            IndexModel page = Create();
            _agents.Setup(a => a.UpdateAgentAsync(5, It.IsAny<AgentProfileRequestData>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Errors = new List<string> { "Phone clash" } });

            Assert.IsType<PageResult>(await page.OnPostAsync());

            Assert.Equal("Phone clash", page.ModelState["Input.Phone"]!.Errors[0].ErrorMessage);
        }
    }

    public class ManageSecurityPagesTests
    {
        private const string UserId = "e41a7d93-2b6c-4a58-8d0f-19c3b5a7e620";
        private const string UserEmail = "elena.stoyanova@gmail.com";
        private const string CurrentPassword = "Winter2025!";
        private const string NewPassword = "Summer2026!";

        private readonly Mock<UserManager<IdentityUser>> _userManager = IdentityMocks.UserManager();
        private readonly Mock<SignInManager<IdentityUser>> _signInManager;
        private readonly Mock<IUserService> _users = new Mock<IUserService>();
        private readonly Mock<IAgentService> _agents = new Mock<IAgentService>();
        private readonly IdentityUser _user = new IdentityUser { Id = UserId, Email = UserEmail };

        public ManageSecurityPagesTests()
        {
            _signInManager = WebTestSupport.SignInManager(_userManager);
        }

        private static ClaimsPrincipal SignedIn(string role = Roles.User)
        {
            return WebTestSupport.User(UserId, UserEmail, role);
        }

        private ChangePasswordModel ChangePassword(bool userExists = true)
        {
            _userManager.Setup(u => u.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(userExists ? _user : null);
            ChangePasswordModel page = new ChangePasswordModel(_userManager.Object, _signInManager.Object, NullLogger<ChangePasswordModel>.Instance)
                .WithPageContext(SignedIn());
            page.Input = new ChangePasswordModel.InputModel { OldPassword = CurrentPassword, NewPassword = NewPassword, ConfirmPassword = NewPassword };

            return page;
        }

        private DeletePersonalDataModel DeleteData(string role = Roles.User, bool userExists = true)
        {
            _userManager.Setup(u => u.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(userExists ? _user : null);
            DeletePersonalDataModel page = new DeletePersonalDataModel(_userManager.Object, _signInManager.Object, _users.Object, NullLogger<DeletePersonalDataModel>.Instance)
                .WithPageContext(SignedIn(role));
            page.Input = new DeletePersonalDataModel.InputModel { Password = CurrentPassword };

            return page;
        }

        [Fact]
        public void ChangePassword_OnGet()
        {
            ChangePassword().OnGet();
        }

        [Fact]
        public async Task ChangePassword_InvalidModel()
        {
            ChangePasswordModel page = ChangePassword();
            page.ModelState.AddModelError("Input.NewPassword", "The New password field is required.");

            Assert.IsType<PageResult>(await page.OnPostAsync());

            _userManager.Verify(u => u.ChangePasswordAsync(It.IsAny<IdentityUser>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task ChangePassword_UnknownUser()
        {
            Assert.IsType<NotFoundResult>(await ChangePassword(userExists: false).OnPostAsync());
        }

        [Fact]
        public async Task ChangePassword_WrongPassword()
        {
            ChangePasswordModel page = ChangePassword();
            _userManager.Setup(u => u.ChangePasswordAsync(_user, CurrentPassword, NewPassword))
                .ReturnsAsync(IdentityResult.Failed(new IdentityError { Code = nameof(IdentityErrorDescriber.PasswordMismatch), Description = "Incorrect password." }));

            Assert.IsType<PageResult>(await page.OnPostAsync());

            Assert.Equal(Messages.Account.CurrentPasswordIncorrectMessage, page.ModelState[string.Empty]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public async Task ChangePassword_OtherFailure()
        {
            ChangePasswordModel page = ChangePassword();
            _userManager.Setup(u => u.ChangePasswordAsync(_user, CurrentPassword, NewPassword))
                .ReturnsAsync(IdentityResult.Failed(new IdentityError { Code = "PasswordTooShort", Description = "Passwords must be at least 6 characters." }));

            Assert.IsType<PageResult>(await page.OnPostAsync());

            Assert.Equal("Passwords must be at least 6 characters.", page.ModelState[string.Empty]!.Errors[0].ErrorMessage);
            _signInManager.Verify(s => s.RefreshSignInAsync(It.IsAny<IdentityUser>()), Times.Never);
        }

        [Fact]
        public async Task ChangePassword_Success()
        {
            ChangePasswordModel page = ChangePassword();
            _userManager.Setup(u => u.ChangePasswordAsync(_user, CurrentPassword, NewPassword)).ReturnsAsync(IdentityResult.Success);

            Assert.IsType<RedirectToPageResult>(await page.OnPostAsync());

            _signInManager.Verify(s => s.RefreshSignInAsync(_user), Times.Once);
            Assert.Equal(Messages.Account.PasswordChangedMessage, page.TempData[TempDataKeys.SuccessMessage]);
        }

        [Fact]
        public void DeleteData_OnGet_Admin()
        {
            RedirectToPageResult result = Assert.IsType<RedirectToPageResult>(DeleteData(Roles.Administrator).OnGet());

            Assert.Equal("./PersonalData", result.PageName);
        }

        [Fact]
        public void DeleteData_OnGet_OtherRoles()
        {
            Assert.IsType<PageResult>(DeleteData(Roles.Agent).OnGet());
            Assert.IsType<PageResult>(DeleteData(Roles.User).OnGet());
        }

        [Fact]
        public async Task DeleteData_InvalidModel()
        {
            DeletePersonalDataModel page = DeleteData();
            page.ModelState.AddModelError("Input.Password", "The Password field is required.");

            Assert.IsType<PageResult>(await page.OnPostAsync());
        }

        [Fact]
        public async Task DeleteData_UnknownUser()
        {
            Assert.IsType<NotFoundResult>(await DeleteData(userExists: false).OnPostAsync());
        }

        [Fact]
        public async Task DeleteData_WrongPassword()
        {
            DeletePersonalDataModel page = DeleteData();
            _userManager.Setup(u => u.CheckPasswordAsync(_user, CurrentPassword)).ReturnsAsync(false);

            Assert.IsType<PageResult>(await page.OnPostAsync());

            Assert.Equal(Messages.Account.IncorrectPasswordMessage, page.ModelState["Input.Password"]!.Errors[0].ErrorMessage);
            _users.Verify(u => u.DeleteUserAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteData_ServiceFailure()
        {
            DeletePersonalDataModel page = DeleteData();
            _userManager.Setup(u => u.CheckPasswordAsync(_user, CurrentPassword)).ReturnsAsync(true);
            _users.Setup(u => u.DeleteUserAsync(UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OperationResponseData { Errors = new List<string> { "Still has properties" } });

            Assert.IsType<PageResult>(await page.OnPostAsync());

            Assert.Equal("Still has properties", page.ModelState[string.Empty]!.Errors[0].ErrorMessage);
            _signInManager.Verify(s => s.SignOutAsync(), Times.Never);
        }

        [Fact]
        public async Task DeleteData_Success()
        {
            DeletePersonalDataModel page = DeleteData();
            _userManager.Setup(u => u.CheckPasswordAsync(_user, CurrentPassword)).ReturnsAsync(true);
            _users.Setup(u => u.DeleteUserAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(new OperationResponseData { Succeeded = true });

            RedirectToPageResult result = Assert.IsType<RedirectToPageResult>(await page.OnPostAsync());

            Assert.Equal("/Account/Login", result.PageName);
            Assert.Equal(Routes.IdentityArea, result.RouteValues!["area"]);
        }

        [Fact]
        public async Task DeleteData_Success_SignsOut()
        {
            DeletePersonalDataModel page = DeleteData();
            _userManager.Setup(u => u.CheckPasswordAsync(_user, CurrentPassword)).ReturnsAsync(true);
            _users.Setup(u => u.DeleteUserAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(new OperationResponseData { Succeeded = true });

            await page.OnPostAsync();

            _signInManager.Verify(s => s.SignOutAsync(), Times.Once);
            Assert.Equal(Messages.Account.AccountDeletedMessage, page.TempData[TempDataKeys.SuccessMessage]);
        }

        [Theory]
        [InlineData(Roles.User, true)]
        [InlineData(Roles.Agent, true)]
        [InlineData(Roles.Administrator, false)]
        public void PersonalData_CanDeleteAccount(string role, bool canDelete)
        {
            PersonalDataModel page = new PersonalDataModel().WithPageContext(SignedIn(role));

            page.OnGet();

            Assert.Equal(canDelete, page.CanDeleteAccount);
        }

        private DownloadPersonalDataModel Download(bool userExists = true)
        {
            _userManager.Setup(u => u.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(userExists ? _user : null);

            return new DownloadPersonalDataModel(_userManager.Object, _agents.Object, NullLogger<DownloadPersonalDataModel>.Instance)
                .WithPageContext(SignedIn(Roles.Agent));
        }

        [Fact]
        public void Download_OnGet_NotFound()
        {
            Assert.IsType<NotFoundResult>(Download().OnGet());
        }

        [Fact]
        public async Task Download_UnknownUser()
        {
            Assert.IsType<NotFoundResult>(await Download(userExists: false).OnPostAsync());
        }

        [Fact]
        public async Task Download_NoProfile()
        {
            FileContentResult file = Assert.IsType<FileContentResult>(await Download().OnPostAsync());

            using JsonDocument json = JsonDocument.Parse(file.FileContents);
            Assert.Equal("application/json", file.ContentType);
            Assert.Equal("HomeHunt-personal-data.json", file.FileDownloadName);
            Assert.False(json.RootElement.TryGetProperty("AgentProfile", out _));
        }

        [Fact]
        public async Task Download_NoProfile_HasEmailAndRole()
        {
            FileContentResult file = Assert.IsType<FileContentResult>(await Download().OnPostAsync());

            using JsonDocument json = JsonDocument.Parse(file.FileContents);
            Assert.Equal(UserEmail, json.RootElement.GetProperty("Email").GetString());
            Assert.Equal(Roles.Agent, json.RootElement.GetProperty("Role").GetString());
        }

        [Fact]
        public async Task Download_Agent_IncludesProfile()
        {
            DownloadPersonalDataModel page = Download();
            _agents.Setup(a => a.GetAgentIdByUserIdAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(5);
            _agents.Setup(a => a.GetAgentForEditAsync(5, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetAgentForEditResponseData { Id = 5, FirstName = "Elena", LastName = "Stoyanova", Phone = "+359889302145", AgencyName = "Sofia Estates" });

            FileContentResult file = Assert.IsType<FileContentResult>(await page.OnPostAsync());

            using JsonDocument json = JsonDocument.Parse(file.FileContents);
            JsonElement profile = json.RootElement.GetProperty("AgentProfile");
            Assert.Equal("Elena", profile.GetProperty("FirstName").GetString());
            Assert.Equal("+359889302145", profile.GetProperty("Phone").GetString());
            Assert.Equal("Sofia Estates", profile.GetProperty("AgencyName").GetString());
        }

        [Fact]
        public async Task Download_ProfileNotLoaded()
        {
            DownloadPersonalDataModel page = Download();
            _agents.Setup(a => a.GetAgentIdByUserIdAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(5);

            FileContentResult file = Assert.IsType<FileContentResult>(await page.OnPostAsync());

            using JsonDocument json = JsonDocument.Parse(file.FileContents);
            Assert.False(json.RootElement.TryGetProperty("AgentProfile", out _));
        }
    }

    public class ManageNavPagesTests
    {
        private static ViewContext ContextWithActivePage(string? activePage)
        {
            ViewContext context = new ViewContext
            {
                ViewData = new ViewDataDictionary(new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(), new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary())
            };

            if (activePage != null)
            {
                context.ViewData["ActivePage"] = activePage;
            }

            return context;
        }

        [Fact]
        public void Names_MatchPages()
        {
            Assert.Equal("Index", ManageNavPages.Index);
            Assert.Equal("ChangePassword", ManageNavPages.ChangePassword);
            Assert.Equal("PersonalData", ManageNavPages.PersonalData);
            Assert.Equal("Email", ManageNavPages.Email);
            Assert.Equal("ExternalLogins", ManageNavPages.ExternalLogins);
            Assert.Equal("TwoFactorAuthentication", ManageNavPages.TwoFactorAuthentication);
        }

        [Fact]
        public void NavClass_OnlyActivePage()
        {
            ViewContext context = ContextWithActivePage(ManageNavPages.ChangePassword);

            Assert.Equal("active", ManageNavPages.ChangePasswordNavClass(context));
            Assert.Equal(string.Empty, ManageNavPages.IndexNavClass(context));
            Assert.Equal(string.Empty, ManageNavPages.PersonalDataNavClass(context));
            Assert.Equal(string.Empty, ManageNavPages.EmailNavClass(context));
            Assert.Equal(string.Empty, ManageNavPages.ExternalLoginsNavClass(context));
            Assert.Equal(string.Empty, ManageNavPages.TwoFactorAuthenticationNavClass(context));
        }

        [Fact]
        public void NavClass_IgnoresCase()
        {
            Assert.Equal("active", ManageNavPages.IndexNavClass(ContextWithActivePage("index")));
            Assert.Equal("active", ManageNavPages.EmailNavClass(ContextWithActivePage("EMAIL")));
            Assert.Equal("active", ManageNavPages.ExternalLoginsNavClass(ContextWithActivePage("ExternalLogins")));
            Assert.Equal("active", ManageNavPages.TwoFactorAuthenticationNavClass(ContextWithActivePage("TwoFactorAuthentication")));
            Assert.Equal("active", ManageNavPages.PersonalDataNavClass(ContextWithActivePage("PersonalData")));
            Assert.Equal(string.Empty, ManageNavPages.IndexNavClass(ContextWithActivePage(null)));
        }
    }
}
