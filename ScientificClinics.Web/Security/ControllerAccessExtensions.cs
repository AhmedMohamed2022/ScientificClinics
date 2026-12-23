using Microsoft.AspNetCore.Mvc;
using ScientificClinics.Application.Security;

namespace ScientificClinics.Web.Security
{
    public static class ControllerAccessExtensions
    {
        /// <summary>
        /// Maps a refused service call to an HTTP result, or returns null when the call was allowed.
        ///   NotFound  -> 404
        ///   Forbidden -> Forbid(): the cookie middleware redirects to /Account/AccessDenied (the 403 page),
        ///                the same page a role check ([Authorize(Roles = "Admin")]) ends on.
        /// Usage:  var denied = this.Denial(outcome); if (denied != null) return denied;
        /// </summary>
        public static IActionResult? Denial(this ControllerBase controller, AccessResult access) =>
            access switch
            {
                AccessResult.NotFound => controller.NotFound(),
                AccessResult.Forbidden => controller.Forbid(),
                _ => null
            };

        public static IActionResult? Denial(this ControllerBase controller, ActionOutcome outcome) =>
            controller.Denial(outcome.Access);
    }
}
