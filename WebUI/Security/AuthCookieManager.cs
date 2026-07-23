using Entity.DTOs;

namespace WebUI.Security
{
    /// <summary>
    /// Carries the JWT pair in HttpOnly cookies. A server-rendered MVC app cannot attach
    /// an Authorization header to ordinary link navigation, and keeping tokens in
    /// JavaScript-reachable storage would expose them to XSS — so the cookie is the
    /// transport and <c>JwtBearerEvents.OnMessageReceived</c> lifts the token out of it.
    /// </summary>
    public sealed class AuthCookieManager
    {
        public const string AccessTokenCookie = "mrs_access_token";
        public const string RefreshTokenCookie = "mrs_refresh_token";

        public void Write(HttpResponse response, AuthTokensDto tokens)
        {
            response.Cookies.Append(AccessTokenCookie, tokens.AccessToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                IsEssential = true,
                // Letting the browser drop the cookie at expiry is what triggers the
                // silent refresh in JwtRefreshMiddleware.
                Expires = tokens.AccessTokenExpiresAt
            });

            response.Cookies.Append(RefreshTokenCookie, tokens.RefreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                IsEssential = true,
                Path = "/",
                Expires = tokens.RefreshTokenExpiresAt
            });
        }

        public void Clear(HttpResponse response)
        {
            var options = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                IsEssential = true,
                Path = "/"
            };

            response.Cookies.Delete(AccessTokenCookie, options);
            response.Cookies.Delete(RefreshTokenCookie, options);
        }

        public static string? ReadAccessToken(HttpContext context)
        {
            // A token minted by the refresh middleware during this very request wins
            // over the cookie, which the browser has not been told about yet.
            if (context.Items.TryGetValue(AccessTokenCookie, out object? refreshed)
                && refreshed is string token
                && !string.IsNullOrEmpty(token))
            {
                return token;
            }

            return context.Request.Cookies[AccessTokenCookie];
        }

        public static string? ReadRefreshToken(HttpContext context)
        {
            return context.Request.Cookies[RefreshTokenCookie];
        }
    }
}
