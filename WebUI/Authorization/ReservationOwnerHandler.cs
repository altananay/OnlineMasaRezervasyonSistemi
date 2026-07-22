using Entity.Concrete;
using Microsoft.AspNetCore.Authorization;
using WebUI.Extensions;

namespace WebUI.Authorization
{
    /// <summary>
    /// Grants access when the principal owns the reservation being acted on, or holds
    /// the Admin role. The reservation is passed as the authorization resource.
    /// </summary>
    public sealed class ReservationOwnerHandler
        : AuthorizationHandler<ReservationOwnerRequirement, Reservation>
    {
        protected override Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            ReservationOwnerRequirement requirement,
            Reservation resource)
        {
            int? userId = context.User.GetUserId();

            if (context.User.IsAdmin() || (userId is not null && resource.UserId == userId))
            {
                context.Succeed(requirement);
            }

            return Task.CompletedTask;
        }
    }
}
