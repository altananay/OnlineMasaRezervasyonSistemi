using System.Globalization;
using System.Security.Claims;
using Entity.Concrete;

namespace WebUI.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        /// <summary>Id of the signed-in user, or null when the request is anonymous.</summary>
        public static int? GetUserId(this ClaimsPrincipal principal)
        {
            string? value = principal.FindFirstValue(ClaimTypes.NameIdentifier);

            return int.TryParse(value, CultureInfo.InvariantCulture, out int id) ? id : null;
        }

        /// <summary>
        /// Id of the signed-in user. Only call from actions guarded by <c>[Authorize]</c>,
        /// where an anonymous request is impossible.
        /// </summary>
        public static int GetRequiredUserId(this ClaimsPrincipal principal)
        {
            return principal.GetUserId()
                ?? throw new InvalidOperationException("The request is not authenticated.");
        }

        public static string GetDisplayName(this ClaimsPrincipal principal)
        {
            return principal.FindFirstValue(ClaimTypes.Name)
                ?? principal.FindFirstValue(ClaimTypes.Email)
                ?? string.Empty;
        }

        public static bool IsAdmin(this ClaimsPrincipal principal) => principal.IsInRole(Role.Admin);
    }
}
