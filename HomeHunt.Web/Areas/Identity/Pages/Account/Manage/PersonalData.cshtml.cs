using HomeHunt.Common;
using HomeHunt.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HomeHunt.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class PersonalDataModel : PageModel
    {
        public bool CanDeleteAccount => User.GetRole() != Roles.Administrator;

        public void OnGet()
        {
        }
    }
}
