using Entity.DTOs;
using Microsoft.AspNetCore.Http;
using Shouldly;
using WebUI.Security;
using Xunit;

namespace WebUI.Tests.Security
{
    public class AuthCookieManagerTests
    {
        private readonly AuthCookieManager _sut = new();

        [Fact]
        public void Write_MarksBothCookiesHttpOnlySecureAndSameSiteStrict()
        {
            var context = new DefaultHttpContext();

            _sut.Write(context.Response, Tokens());

            List<string> cookies = [.. context.Response.Headers.SetCookie.ToString()
                .Split("mrs_", StringSplitOptions.RemoveEmptyEntries)];

            cookies.Count.ShouldBe(2);
            foreach (string cookie in cookies)
            {
                cookie.ShouldContain("httponly", Case.Insensitive);
                cookie.ShouldContain("secure", Case.Insensitive);
                cookie.ShouldContain("samesite=strict", Case.Insensitive);
            }
        }

        [Fact]
        public void ReadAccessToken_PrefersATokenMintedDuringThisRequest()
        {
            var context = new DefaultHttpContext();
            context.Request.Headers.Cookie = $"{AuthCookieManager.AccessTokenCookie}=from-cookie";
            context.Items[AuthCookieManager.AccessTokenCookie] = "just-refreshed";

            AuthCookieManager.ReadAccessToken(context).ShouldBe("just-refreshed");
        }

        [Fact]
        public void ReadAccessToken_FallsBackToTheCookie()
        {
            var context = new DefaultHttpContext();
            context.Request.Headers.Cookie = $"{AuthCookieManager.AccessTokenCookie}=from-cookie";

            AuthCookieManager.ReadAccessToken(context).ShouldBe("from-cookie");
        }

        [Fact]
        public void ReadAccessToken_ReturnsNull_WhenTheRequestCarriesNoToken()
        {
            AuthCookieManager.ReadAccessToken(new DefaultHttpContext()).ShouldBeNull();
        }

        [Fact]
        public void Clear_ExpiresBothCookies()
        {
            var context = new DefaultHttpContext();

            _sut.Clear(context.Response);

            string header = context.Response.Headers.SetCookie.ToString();
            header.ShouldContain(AuthCookieManager.AccessTokenCookie);
            header.ShouldContain(AuthCookieManager.RefreshTokenCookie);
            header.ShouldContain("expires=Thu, 01 Jan 1970", Case.Insensitive);
        }

        private static AuthTokensDto Tokens() => new()
        {
            AccessToken = "access",
            AccessTokenExpiresAt = DateTime.UtcNow.AddMinutes(15),
            RefreshToken = "refresh",
            RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7)
        };
    }
}
