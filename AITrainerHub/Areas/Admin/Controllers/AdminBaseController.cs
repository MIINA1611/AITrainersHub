using AITrainersHub.Domain.Enums;
using AITrainersHub.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace AITrainerHub.Area.Admin.Controllers
{
    /// <summary>
    /// Base controller for every page in the Admin Area. The Admin role is
    /// enforced here so a newly added admin controller cannot accidentally be
    /// exposed to anonymous visitors or non-admin accounts. Each request also
    /// verifies that the account is still active and not locked, so
    /// deactivating an administrator takes effect immediately.
    /// </summary>
    [Area("Admin")]
    [Authorize(Roles = Helpers.AdminRole)]
    public abstract class AdminBaseController : Controller
    {
        public override async Task OnActionExecutionAsync(
            ActionExecutingContext context,
            ActionExecutionDelegate next)
        {
            var services = HttpContext.RequestServices;
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var signInManager = services.GetRequiredService<SignInManager<ApplicationUser>>();

            var user = await userManager.GetUserAsync(User);
            var isLockedOut = user?.LockoutEnd.HasValue == true &&
                              user.LockoutEnd.Value > DateTimeOffset.UtcNow;

            if (user is null || !user.IsActive || isLockedOut)
            {
                await signInManager.SignOutAsync();
                TempData["Error"] = "Your administrator account is inactive or locked. Please contact a system administrator.";
                context.Result = RedirectToPage("/Account/Login", new { area = "Identity" });
                return;
            }

            await next();
        }
    }
}
