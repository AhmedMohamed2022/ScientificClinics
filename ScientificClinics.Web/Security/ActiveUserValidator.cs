using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ScientificClinics.Infrastructure;

namespace ScientificClinics.Web.Security
{
    /// <summary>
    /// A soft-deleted user (ApplicationUser.IsDeleted) must not stay signed in.
    /// Identity's own security-stamp check only runs every 30 minutes, so this runs on EVERY request
    /// (one primary-key lookup). When the account is gone or deleted the cookie is rejected and cleared and the
    /// request continues as anonymous, i.e. the fallback policy sends the browser to the login page.
    /// Hooked up in Program.cs (ConfigureApplicationCookie), after Identity's own validation.
    /// </summary>
    public static class ActiveUserValidator
    {
        public static async Task ValidateAsync(CookieValidatePrincipalContext context)
        {
            var userId = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            bool active = false;
            if (!string.IsNullOrEmpty(userId))
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
                active = await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId && !u.IsDeleted);
            }

            if (!active)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
            }
        }
    }
}
