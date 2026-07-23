using Business.Abstract;
using Business.Exceptions;
using Entity.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebUI.Extensions;
using WebUI.Security;

namespace WebUI.Controllers
{
    public class AccountController : AppController
    {
        private readonly IAuthService _authService;
        private readonly IUserService _userService;
        private readonly IReservationService _reservationService;
        private readonly AuthCookieManager _cookieManager;
        private readonly IValidator<LoginDto> _loginValidator;
        private readonly IValidator<RegisterDto> _registerValidator;

        public AccountController(
            IAuthService authService,
            IUserService userService,
            IReservationService reservationService,
            AuthCookieManager cookieManager,
            IValidator<LoginDto> loginValidator,
            IValidator<RegisterDto> registerValidator)
        {
            _authService = authService;
            _userService = userService;
            _reservationService = reservationService;
            _cookieManager = cookieManager;
            _loginValidator = loginValidator;
            _registerValidator = registerValidator;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;

            return View(new LoginDto());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginDto model,
            string? returnUrl = null,
            CancellationToken cancellationToken = default)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!await ValidateAsync(_loginValidator, model, cancellationToken))
            {
                return View(model);
            }

            try
            {
                AuthTokensDto tokens = await _authService.LoginAsync(model, ClientIp(), cancellationToken);
                _cookieManager.Write(Response, tokens);
            }
            catch (BusinessException exception)
            {
                AddBusinessError(exception);
                return View(model);
            }

            // Housekeeping the pre-modernization code also did on sign-in: bookings whose
            // end time has passed are moved out of the pending state.
            int? userId = await ResolveUserIdAsync(model.Email, cancellationToken);

            if (userId is not null)
            {
                await _reservationService.CompleteElapsedAsync(userId.Value, cancellationToken);
            }

            return RedirectToLocal(returnUrl);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new RegisterDto());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterDto model, CancellationToken cancellationToken)
        {
            if (!await ValidateAsync(_registerValidator, model, cancellationToken))
            {
                return View(model);
            }

            try
            {
                AuthTokensDto tokens = await _authService.RegisterAsync(model, ClientIp(), cancellationToken);
                _cookieManager.Write(Response, tokens);
            }
            catch (BusinessException exception)
            {
                AddBusinessError(exception);
                return View(model);
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout(CancellationToken cancellationToken)
        {
            await _authService.LogoutAsync(AuthCookieManager.ReadRefreshToken(HttpContext), cancellationToken);
            _cookieManager.Clear(Response);

            return RedirectToAction(nameof(Login));
        }

        /// <summary>Revokes every session of the signed-in user, on every device.</summary>
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LogoutEverywhere(CancellationToken cancellationToken)
        {
            await _authService.RevokeAllAsync(User.GetRequiredUserId(), cancellationToken);
            _cookieManager.Clear(Response);

            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied() => View();

        private string? ClientIp() => HttpContext.Connection.RemoteIpAddress?.ToString();

        private async Task<int?> ResolveUserIdAsync(string email, CancellationToken cancellationToken)
        {
            return (await _userService.GetByEmailAsync(email.Trim().ToLowerInvariant(), cancellationToken))?.Id;
        }

        private IActionResult RedirectToLocal(string? returnUrl)
        {
            return Url.IsLocalUrl(returnUrl)
                ? Redirect(returnUrl)
                : RedirectToAction("Index", "Home");
        }
    }
}
