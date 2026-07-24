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
        private readonly IValidator<ProfileEditRequestDto> _profileValidator;

        public ProfileController(
            IUserService userService,
            IReservationService reservationService,
            IValidator<ProfileEditRequestDto> profileValidator)
        {
            _userService = userService;
            _reservationService = reservationService;
            _profileValidator = profileValidator;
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

            return View(new ProfileEditRequestDto
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                PhoneNumber = user.PhoneNumber,
                JobTitle = user.JobTitle,
                DepartmentId = user.DepartmentId
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProfileEditRequestDto model, CancellationToken cancellationToken)
        {
            if (!await ValidateAsync(_profileValidator, model, cancellationToken))
            {
                return View(model);
            }

            User current = await _userService.GetByIdAsync(User.GetRequiredUserId(), cancellationToken);

            // The DTO carries no email, role, activation or password fields, so a crafted
            // form cannot change the address, escalate the role or reactivate the account.
            current.FirstName = model.FirstName;
            current.LastName = model.LastName;
            current.PhoneNumber = model.PhoneNumber;
            current.JobTitle = model.JobTitle;
            current.DepartmentId = model.DepartmentId;

            await _userService.UpdateAsync(current, cancellationToken);
            Notify("Profil bilgileriniz güncellendi.");

            return RedirectToAction(nameof(Index));
        }
    }
}
