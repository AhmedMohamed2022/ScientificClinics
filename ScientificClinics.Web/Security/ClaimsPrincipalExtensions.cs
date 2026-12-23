using System.Security.Claims;
using ScientificClinics.Application.Security;

namespace ScientificClinics.Web.Security
{
    public static class ClaimsPrincipalExtensions
    {
        /// <summary>
        /// The actor for the current request, built ONLY from the signed-in cookie (user id + Admin role).
        /// Never build an actor from a form field or a query string.
        /// </summary>
        public static Actor ToActor(this ClaimsPrincipal user) =>
            new Actor(user.FindFirst(ClaimTypes.NameIdentifier)?.Value, user.IsInRole("Admin"));
    }
}
