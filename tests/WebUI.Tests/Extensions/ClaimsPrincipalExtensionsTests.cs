using System.Security.Claims;
using Entity.Concrete;
using Shouldly;
using WebUI.Extensions;
using Xunit;

namespace WebUI.Tests.Extensions
{
    public class ClaimsPrincipalExtensionsTests
    {
        [Fact]
        public void GetUserId_ReadsTheNameIdentifierClaim()
        {
            Principal(new Claim(ClaimTypes.NameIdentifier, "42")).GetUserId().ShouldBe(42);
        }

        [Fact]
        public void GetUserId_ReturnsNull_WhenTheClaimIsAbsent()
        {
            Principal().GetUserId().ShouldBeNull();
        }

        [Fact]
        public void GetUserId_ReturnsNull_WhenTheClaimIsNotANumber()
        {
            Principal(new Claim(ClaimTypes.NameIdentifier, "abc")).GetUserId().ShouldBeNull();
        }

        [Fact]
        public void GetRequiredUserId_Throws_ForAnAnonymousPrincipal()
        {
            Should.Throw<InvalidOperationException>(() => Principal().GetRequiredUserId());
        }

        [Fact]
        public void GetDisplayName_PrefersTheNameClaim()
        {
            ClaimsPrincipal principal = Principal(
                new Claim(ClaimTypes.Name, "Ayşe Yılmaz"),
                new Claim(ClaimTypes.Email, "ayse@example.com"));

            principal.GetDisplayName().ShouldBe("Ayşe Yılmaz");
        }

        [Fact]
        public void GetDisplayName_FallsBackToEmail()
        {
            Principal(new Claim(ClaimTypes.Email, "ayse@example.com"))
                .GetDisplayName().ShouldBe("ayse@example.com");
        }

        [Fact]
        public void GetDisplayName_ReturnsEmpty_WhenNeitherClaimExists()
        {
            Principal().GetDisplayName().ShouldBeEmpty();
        }

        [Theory]
        [InlineData(Role.Admin, true)]
        [InlineData(Role.User, false)]
        public void IsAdmin_ChecksTheRoleClaim(string role, bool expected)
        {
            Principal(new Claim(ClaimTypes.Role, role)).IsAdmin().ShouldBe(expected);
        }

        private static ClaimsPrincipal Principal(params Claim[] claims)
        {
            return new ClaimsPrincipal(new ClaimsIdentity(
                claims, "Test", ClaimTypes.Name, ClaimTypes.Role));
        }
    }
}
