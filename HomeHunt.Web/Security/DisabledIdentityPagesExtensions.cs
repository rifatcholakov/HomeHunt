using HomeHunt.Common;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HomeHunt.Security
{
    // These account pages don't work yet, so I hide them instead of deleting them. The files stay in the project,
    // only the routes are removed. To use a page later, delete its line from DisabledPages and add its link back to _ManageNav.
    public static class DisabledIdentityPagesExtensions
    {
        private static readonly HashSet<string> DisabledPages = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            // Need an email service to send the confirmation link
            "/Account/Manage/Email",
            "/Account/ConfirmEmailChange",

            // No external login providers set up
            "/Account/Manage/ExternalLogins",
            "/Account/Manage/SetPassword",

            // Two-factor authentication is not used yet
            "/Account/Manage/TwoFactorAuthentication",
            "/Account/Manage/EnableAuthenticator",
            "/Account/Manage/ResetAuthenticator",
            "/Account/Manage/Disable2fa",
            "/Account/Manage/GenerateRecoveryCodes",
            "/Account/Manage/ShowRecoveryCodes"
        };

        public static IServiceCollection DisableUnusedIdentityPages(this IServiceCollection services)
        {
            return services.Configure<RazorPagesOptions>(options => options.Conventions.Add(new DisabledPagesConvention()));
        }

        private sealed class DisabledPagesConvention : IPageRouteModelConvention
        {
            public void Apply(PageRouteModel model)
            {
                if (model.AreaName == Routes.IdentityArea && DisabledPages.Contains(model.ViewEnginePath))
                {
                    model.Selectors.Clear();
                }
            }
        }
    }
}
