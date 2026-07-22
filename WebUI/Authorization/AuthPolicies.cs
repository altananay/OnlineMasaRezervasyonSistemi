using Microsoft.AspNetCore.Authorization;

namespace WebUI.Authorization
{
    public static class AuthPolicies
    {
        /// <summary>The signed-in user owns the reservation, or is an administrator.</summary>
        public const string ReservationOwner = "ReservationOwner";
    }

    public sealed class ReservationOwnerRequirement : IAuthorizationRequirement
    {
    }
}
