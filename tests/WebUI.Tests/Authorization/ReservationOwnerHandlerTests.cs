using System.Security.Claims;
using Entity.Concrete;
using Microsoft.AspNetCore.Authorization;
using Shouldly;
using WebUI.Authorization;
using Xunit;

namespace WebUI.Tests.Authorization
{
    public class ReservationOwnerHandlerTests
    {
        private readonly ReservationOwnerHandler _sut = new();
        private readonly ReservationOwnerRequirement _requirement = new();

        [Fact]
        public async Task Succeeds_WhenThePrincipalOwnsTheReservation()
        {
            AuthorizationHandlerContext context = Context(
                Principal(userId: 7), new Reservation { Id = 1, UserId = 7 });

            await _sut.HandleAsync(context);

            context.HasSucceeded.ShouldBeTrue();
        }

        [Fact]
        public async Task Fails_WhenTheReservationBelongsToSomeoneElse()
        {
            AuthorizationHandlerContext context = Context(
                Principal(userId: 7), new Reservation { Id = 1, UserId = 8 });

            await _sut.HandleAsync(context);

            context.HasSucceeded.ShouldBeFalse();
        }

        [Fact]
        public async Task Succeeds_ForAnAdministratorOnSomeoneElsesReservation()
        {
            AuthorizationHandlerContext context = Context(
                Principal(userId: 7, role: Role.Admin), new Reservation { Id = 1, UserId = 8 });

            await _sut.HandleAsync(context);

            context.HasSucceeded.ShouldBeTrue();
        }

        [Fact]
        public async Task Fails_ForAnAnonymousPrincipal()
        {
            AuthorizationHandlerContext context = Context(
                new ClaimsPrincipal(new ClaimsIdentity()), new Reservation { Id = 1, UserId = 7 });

            await _sut.HandleAsync(context);

            context.HasSucceeded.ShouldBeFalse();
        }

        private AuthorizationHandlerContext Context(ClaimsPrincipal user, Reservation resource)
        {
            return new AuthorizationHandlerContext([_requirement], user, resource);
        }

        private static ClaimsPrincipal Principal(int userId, string role = Role.User)
        {
            return new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                    new Claim(ClaimTypes.Role, role)
                ],
                authenticationType: "Test",
                nameType: ClaimTypes.Name,
                roleType: ClaimTypes.Role));
        }
    }
}
