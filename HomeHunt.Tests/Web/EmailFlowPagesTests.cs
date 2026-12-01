using System.Text;
using HomeHunt.Areas.Identity.Pages.Account;
using HomeHunt.Common;
using HomeHunt.Tests.TestSupport;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Moq;

namespace HomeHunt.Tests.Web
{
    public class ForgotPasswordPageTests
    {
        private readonly Mock<UserManager<IdentityUser>> _userManager = IdentityMocks.UserManager();
        private readonly Mock<IEmailSender> _emailSender = new Mock<IEmailSender>();

        private ForgotPasswordModel Create(string email = "georgi.dimitrov@gmail.com")
        {
            ForgotPasswordModel page = new ForgotPasswordModel(_userManager.Object, _emailSender.Object)
                .WithPageContext(WebTestSupport.Anonymous());
            page.Input = new ForgotPasswordModel.InputModel { Email = email };

            return page;
        }

        private static void AssertGoesToTheConfirmation(IActionResult result)
        {
            Assert.Equal("./ForgotPasswordConfirmation", Assert.IsType<RedirectToPageResult>(result).PageName);
        }

        [Fact]
        public async Task InvalidInput_ShowsPage()
        {
            ForgotPasswordModel page = Create();
            page.ModelState.AddModelError("Input.Email", "The Email field is required.");

            Assert.IsType<PageResult>(await page.OnPostAsync());
        }

        [Fact]
        public async Task UnknownEmail_SendsNothing()
        {
            AssertGoesToTheConfirmation(await Create("nikolay.angelov@abv.bg").OnPostAsync());

            _emailSender.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task UnconfirmedAccount_SendsNothing()
        {
            IdentityUser user = new IdentityUser { Email = "elena.stoyanova@gmail.com" };
            _userManager.Setup(u => u.FindByEmailAsync("elena.stoyanova@gmail.com")).ReturnsAsync(user);
            _userManager.Setup(u => u.IsEmailConfirmedAsync(user)).ReturnsAsync(false);

            AssertGoesToTheConfirmation(await Create("elena.stoyanova@gmail.com").OnPostAsync());

            _emailSender.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task ConfirmedAccount_GetsResetLink()
        {
            IdentityUser user = new IdentityUser { Email = "georgi.dimitrov@gmail.com" };
            _userManager.Setup(u => u.FindByEmailAsync("georgi.dimitrov@gmail.com")).ReturnsAsync(user);
            _userManager.Setup(u => u.IsEmailConfirmedAsync(user)).ReturnsAsync(true);
            _userManager.Setup(u => u.GeneratePasswordResetTokenAsync(user)).ReturnsAsync("CfDJ8Nw2Hq5sXr8vTb1kYd7mPzLe");
            _userManager.Setup(u => u.GetEmailAsync(user)).ReturnsAsync("georgi.dimitrov@gmail.com");

            AssertGoesToTheConfirmation(await Create().OnPostAsync());

            _emailSender.Verify(
                e => e.SendEmailAsync("georgi.dimitrov@gmail.com", "Reset Password", It.Is<string>(body => body.Contains("clicking here"))),
                Times.Once);
        }

        [Fact]
        public async Task NoStoredEmail_Throws()
        {
            IdentityUser user = new IdentityUser();
            _userManager.Setup(u => u.FindByEmailAsync("georgi.dimitrov@gmail.com")).ReturnsAsync(user);
            _userManager.Setup(u => u.IsEmailConfirmedAsync(user)).ReturnsAsync(true);
            _userManager.Setup(u => u.GeneratePasswordResetTokenAsync(user)).ReturnsAsync("CfDJ8Nw2Hq5sXr8vTb1kYd7mPzLe");

            await Assert.ThrowsAsync<InvalidOperationException>(() => Create().OnPostAsync());
        }
    }

    public class ResetPasswordPageTests
    {
        private const string Email = "maria.georgieva@gmail.com";
        private const string NewPassword = "Varna!Sea2026";
        private const string ResetCode = "CfDJ8PzQk1mL9wXv3TnUe6RaYb2H";

        private readonly Mock<UserManager<IdentityUser>> _userManager = IdentityMocks.UserManager();

        private ResetPasswordModel Create()
        {
            ResetPasswordModel page = new ResetPasswordModel(_userManager.Object).WithPageContext(WebTestSupport.Anonymous());
            page.Input = new ResetPasswordModel.InputModel
            {
                Email = Email,
                Password = NewPassword,
                ConfirmPassword = NewPassword,
                Code = ResetCode
            };

            return page;
        }

        [Fact]
        public void OnGet_NoCode_BadRequest()
        {
            Assert.IsType<BadRequestObjectResult>(Create().OnGet());
        }

        [Fact]
        public void OnGet_DecodesCode()
        {
            ResetPasswordModel page = Create();
            string encoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes("CfDJ8Mz+Qx/7aLw3=="));

            Assert.IsType<PageResult>(page.OnGet(encoded));

            Assert.Equal("CfDJ8Mz+Qx/7aLw3==", page.Input.Code);
        }

        [Fact]
        public async Task OnPost_InvalidModel_ShowsPage()
        {
            ResetPasswordModel page = Create();
            page.ModelState.AddModelError("Input.Password", "The Password field is required.");

            Assert.IsType<PageResult>(await page.OnPostAsync());
        }

        [Fact]
        public async Task OnPost_UnknownEmail_RedirectsAnyway()
        {
            RedirectToPageResult result = Assert.IsType<RedirectToPageResult>(await Create().OnPostAsync());

            Assert.Equal("./ResetPasswordConfirmation", result.PageName);
            _userManager.Verify(u => u.ResetPasswordAsync(It.IsAny<IdentityUser>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task OnPost_Success_GoesToConfirmation()
        {
            IdentityUser user = new IdentityUser { Email = Email };
            _userManager.Setup(u => u.FindByEmailAsync(Email)).ReturnsAsync(user);
            _userManager.Setup(u => u.ResetPasswordAsync(user, ResetCode, NewPassword)).ReturnsAsync(IdentityResult.Success);

            RedirectToPageResult result = Assert.IsType<RedirectToPageResult>(await Create().OnPostAsync());

            Assert.Equal("./ResetPasswordConfirmation", result.PageName);
        }

        [Fact]
        public async Task OnPost_BadToken_ShowsErrors()
        {
            IdentityUser user = new IdentityUser { Email = Email };
            ResetPasswordModel page = Create();
            _userManager.Setup(u => u.FindByEmailAsync(Email)).ReturnsAsync(user);
            _userManager.Setup(u => u.ResetPasswordAsync(user, ResetCode, NewPassword)).ReturnsAsync(IdentityMocks.Failed("Invalid token."));

            Assert.IsType<PageResult>(await page.OnPostAsync());

            Assert.Equal("Invalid token.", page.ModelState[string.Empty]!.Errors[0].ErrorMessage);
        }
    }

    public class ConfirmEmailPageTests
    {
        private const string UserId = "8f3a6c52-1d9e-4b70-a3c4-2e5b7d91f068";

        private readonly Mock<UserManager<IdentityUser>> _userManager = IdentityMocks.UserManager();

        private ConfirmEmailModel Create()
        {
            return new ConfirmEmailModel(_userManager.Object).WithPageContext(WebTestSupport.Anonymous());
        }

        [Theory]
        [InlineData(null, "Q2ZESjhLbTNaeVc5")]
        [InlineData("c4e81b07-62fa-4a3d-b5d9-0e7f3a29c614", null)]
        public async Task MissingLinkPart_GoesHome(string? userId, string? code)
        {
            Assert.IsType<RedirectToPageResult>(await Create().OnGetAsync(userId!, code!));
        }

        [Fact]
        public async Task UnknownUser_NotFound()
        {
            string code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes("CfDJ8Hq4Vb9Tn2"));

            Assert.IsType<NotFoundObjectResult>(await Create().OnGetAsync("e07d52a9-8b13-4f6c-9a40-71c3d8b5e2f9", code));
        }

        [Theory]
        [InlineData(true, "Thank you for confirming your email.")]
        [InlineData(false, "Error confirming your email.")]
        public async Task StatusMessage_DependsOnToken(bool accepted, string expected)
        {
            IdentityUser user = new IdentityUser { Id = UserId };
            ConfirmEmailModel page = Create();
            string encodedCode = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes("CfDJ8Kq3Vn7xT2mZpL9w"));
            _userManager.Setup(u => u.FindByIdAsync(UserId)).ReturnsAsync(user);
            _userManager.Setup(u => u.ConfirmEmailAsync(user, "CfDJ8Kq3Vn7xT2mZpL9w"))
                .ReturnsAsync(accepted ? IdentityResult.Success : IdentityMocks.Failed("Invalid token."));

            Assert.IsType<PageResult>(await page.OnGetAsync(UserId, encodedCode));

            Assert.Equal(expected, page.StatusMessage);
        }
    }

    public class ResendEmailConfirmationPageTests
    {
        private const string Email = "ivan.petrov@gmail.com";
        private const string UserId = "2d7b94e1-5c08-4f3a-8e6d-b1a0c9372f54";

        private readonly Mock<UserManager<IdentityUser>> _userManager = IdentityMocks.UserManager();
        private readonly Mock<IEmailSender> _emailSender = new Mock<IEmailSender>();

        private ResendEmailConfirmationModel Create()
        {
            ResendEmailConfirmationModel page = new ResendEmailConfirmationModel(_userManager.Object, _emailSender.Object)
                .WithPageContext(WebTestSupport.Anonymous());
            page.Input = new ResendEmailConfirmationModel.InputModel { Email = Email };

            return page;
        }

        [Fact]
        public void OnGet_ShowsPage()
        {
            Create().OnGet();
        }

        [Fact]
        public async Task InvalidInput_ShowsPage()
        {
            ResendEmailConfirmationModel page = Create();
            page.ModelState.AddModelError("Input.Email", "The Email field is required.");

            Assert.IsType<PageResult>(await page.OnPostAsync());
        }

        [Fact]
        public async Task UnknownEmail_SameMessage()
        {
            ResendEmailConfirmationModel unknown = Create();

            Assert.IsType<PageResult>(await unknown.OnPostAsync());

            Assert.Equal("Verification email sent. Please check your email.", unknown.ModelState[string.Empty]!.Errors[0].ErrorMessage);
            _emailSender.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task KnownEmail_GetsNewLink()
        {
            IdentityUser user = new IdentityUser { Id = UserId, Email = Email };
            ResendEmailConfirmationModel page = Create();
            _userManager.Setup(u => u.FindByEmailAsync(Email)).ReturnsAsync(user);
            _userManager.Setup(u => u.GetUserIdAsync(user)).ReturnsAsync(UserId);
            _userManager.Setup(u => u.GenerateEmailConfirmationTokenAsync(user)).ReturnsAsync("CfDJ8Rt6Yc3Wm1BnXq5HvLzKe2A");
            _userManager.Setup(u => u.GetEmailAsync(user)).ReturnsAsync(Email);

            Assert.IsType<PageResult>(await page.OnPostAsync());

            Assert.Equal("Verification email sent. Please check your email.", page.ModelState[string.Empty]!.Errors[0].ErrorMessage);
            _emailSender.Verify(e => e.SendEmailAsync(Email, "Confirm your email", It.IsAny<string>()), Times.Once);
        }

        [Fact]
        public async Task NoStoredEmail_Throws()
        {
            IdentityUser user = new IdentityUser { Id = UserId };
            _userManager.Setup(u => u.FindByEmailAsync(Email)).ReturnsAsync(user);
            _userManager.Setup(u => u.GenerateEmailConfirmationTokenAsync(user)).ReturnsAsync("CfDJ8Rt6Yc3Wm1BnXq5HvLzKe2A");

            await Assert.ThrowsAsync<InvalidOperationException>(() => Create().OnPostAsync());
        }
    }
}
