using Business.Abstract;
using Entity.Concrete;
using Entity.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebUI.Extensions;

namespace WebUI.Controllers
{
    [Authorize]
    public class ProfileController : AppController
    {
        private readonly IUserService _userService;
        private readonly IReservationService _reservationService;
        private readonly IValidator<User> _userValidator;

        public ProfileController(
            IUserService userService,
            IReservationService reservationService,
            IValidator<User> userValidator)
        {
            _userService = userService;
            _reservationService = reservationService;
            _userValidator = userValidator;
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            int userId = User.GetRequiredUserId();

            UserDto profile = await _userService.GetUserDtoByIdAsync(userId, cancellationToken);
            ViewBag.Reservations = await _reservationService.GetByUserAsync(userId, cancellationToken);

            return View(profile);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(CancellationToken cancellationToken)
        {
            // Always the signed-in user's own record — the id is never taken from the URL.
            User user = await _userService.GetByIdAsync(User.GetRequiredUserId(), cancellationToken);

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(User model, CancellationToken cancellationToken)
        {
            User current = await _userService.GetByIdAsync(User.GetRequiredUserId(), cancellationToken);

            // Only the profile fields are writable; role, activation state and password
            // material stay as stored so a crafted form cannot escalate privileges.
            current.FirstName = model.FirstName;
            current.LastName = model.LastName;
            current.PhoneNumber = model.PhoneNumber;
            current.JobTitle = model.JobTitle;
            current.DepartmentId = model.DepartmentId;

            if (!await ValidateAsync(_userValidator, current, cancellationToken))
            {
                return View(current);
            }

            await _userService.UpdateAsync(current, cancellationToken);
            Notify("Profil bilgileriniz güncellendi.");

            return RedirectToAction(nameof(Index));
        }
    }
}
