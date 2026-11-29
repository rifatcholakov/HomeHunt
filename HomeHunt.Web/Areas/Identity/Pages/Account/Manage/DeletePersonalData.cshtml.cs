using System.ComponentModel.DataAnnotations;
using HomeHunt.Common;
using HomeHunt.Extensions;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using static HomeHunt.Common.Messages.Account;

namespace HomeHunt.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class DeletePersonalDataModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly IUserService _userService;
        private readonly ILogger<DeletePersonalDataModel> _logger;

        public DeletePersonalDataModel(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager,
            IUserService userService,
            ILogger<DeletePersonalDataModel> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _userService = userService;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        public class InputModel
        {
            [Required(ErrorMessage = PasswordRequiredMessage)]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;
        }

        public IActionResult OnGet()
        {
            return User.GetRole() == Roles.Administrator
                ? RedirectToPage("./PersonalData")
                : Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            IdentityUser? user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound();
            }

            if (!await _userManager.CheckPasswordAsync(user, Input.Password))
            {
                ModelState.AddModelError($"{nameof(Input)}.{nameof(Input.Password)}", IncorrectPasswordMessage);
                return Page();
            }

            OperationResponseData result = await _userService.DeleteUserAsync(user.Id, HttpContext.RequestAborted);

            if (!result.Succeeded)
            {
                foreach (string error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error);
                }

                return Page();
            }

            await _signInManager.SignOutAsync();
            _logger.LogInformation("User {UserId} deleted their own account.", user.Id);

            TempData[TempDataKeys.SuccessMessage] = AccountDeletedMessage;
            return RedirectToPage("/Account/Login", new { area = Routes.IdentityArea });
        }
    }
}
