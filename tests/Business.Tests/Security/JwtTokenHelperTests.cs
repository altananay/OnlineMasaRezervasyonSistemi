using System.Security.Claims;
using Business.Tests.TestSupport;
using Core.Security.Jwt;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Shouldly;
using Xunit;

namespace Business.Tests.Security
{
    public class JwtTokenHelperTests
    {
        private static readonly DateTime Now = new(2026, 7, 23, 10, 0, 0, DateTimeKind.Utc);

        private readonly FixedTimeProvider _time = new(Now);
        private readonly JwtTokenHelper _helper;

        public JwtTokenHelperTests()
        {
            var options = new JwtOptions
            {
                Issuer = "masa-rezervasyon",
                Audience = "masa-rezervasyon-web",
                SigningKey = "test-signing-key-that-is-long-enough-for-hmac-sha256",
                AccessTokenMinutes = 15,
                RefreshTokenDays = 7
            };

            _helper = new JwtTokenHelper(Microsoft.Extensions.Options.Options.Create(options), _time);
        }

        [Fact]
        public void CreateAccessToken_WritesEveryClaimTheAppAuthorizesOn()
        {
            AccessToken token = _helper.CreateAccessToken(
                new TokenSubject(42, "ayse@example.com", "Ayşe Yılmaz", "Admin", TokenVersion: 3));

            JsonWebToken parsed = new JsonWebTokenHandler().ReadJsonWebToken(token.Token);

            parsed.GetClaim(ClaimTypes.NameIdentifier).Value.ShouldBe("42");
            parsed.GetClaim(ClaimTypes.Email).Value.ShouldBe("ayse@example.com");
            parsed.GetClaim(ClaimTypes.Name).Value.ShouldBe("Ayşe Yılmaz");
            parsed.GetClaim(ClaimTypes.Role).Value.ShouldBe("Admin");
            parsed.GetClaim(JwtTokenHelper.TokenVersionClaim).Value.ShouldBe("3");
        }

        [Fact]
        public void CreateAccessToken_SetsIssuerAudienceAndExpiryFromOptions()
        {
            AccessToken token = _helper.CreateAccessToken(
                new TokenSubject(1, "a@b.com", "A B", "User", 1));

            JsonWebToken parsed = new JsonWebTokenHandler().ReadJsonWebToken(token.Token);

            parsed.Issuer.ShouldBe("masa-rezervasyon");
            parsed.Audiences.ShouldContain("masa-rezervasyon-web");
            token.ExpiresAt.ShouldBe(Now.AddMinutes(15));
            parsed.ValidTo.ShouldBe(Now.AddMinutes(15), TimeSpan.FromSeconds(1));
        }

        [Fact]
        public void CreateRefreshToken_ReturnsAnUnpredictableValueEachCall()
        {
            string[] tokens = Enumerable.Range(0, 100)
                .Select(_ => _helper.CreateRefreshToken())
                .ToArray();

            tokens.Distinct().Count().ShouldBe(100);
            Convert.FromBase64String(tokens[0]).Length.ShouldBe(64);
        }
    }
}
