using Business.Abstract;
using Business.Exceptions;
using Entity.DTOs;

namespace WebUI.Security
{
    /// <summary>
    /// Silently exchanges an expired access token for a fresh one. Access tokens live
    /// 15 minutes; without this, a user reading a page for a quarter of an hour would be
    /// bounced to the sign-in screen even though their 7-day refresh token is still valid.
    /// Runs before authentication so the new token is available to the JWT handler.
    /// </summary>
    public sealed class JwtRefreshMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<JwtRefreshMiddleware> _logger;

        public JwtRefreshMiddleware(RequestDelegate next, ILogger<JwtRefreshMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(
            HttpContext context,
            IAuthService authService,
            AuthCookieManager cookieManager)
        {
            bool accessTokenMissing = string.IsNullOrEmpty(
                context.Request.Cookies[AuthCookieManager.AccessTokenCookie]);

            string? refreshToken = AuthCookieManager.ReadRefreshToken(context);

            if (accessTokenMissing && !string.IsNullOrEmpty(refreshToken))
            {
                try
                {
                    AuthTokensDto tokens = await authService.RefreshAsync(
                        refreshToken, context.Connection.RemoteIpAddress?.ToString(), context.RequestAborted);

                    cookieManager.Write(context.Response, tokens);
                    context.Items[AuthCookieManager.AccessTokenCookie] = tokens.AccessToken;
                }
                catch (BusinessException)
                {
                    // Expired, revoked or replayed — drop the cookies and let the
                    // request continue as anonymous.
                    _logger.LogDebug("Refresh token rejected; clearing authentication cookies.");
                    cookieManager.Clear(context.Response);
                }
            }

            await _next(context);
        }
    }
}
