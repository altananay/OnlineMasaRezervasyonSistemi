using Business.Abstract;
using Entity.Concrete;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebUI.Controllers
{
    [Authorize(Roles = Role.Admin)]
    public class UsersController : AppController
    {
        private readonly IUserService _userService;
        private readonly IValidator<User> _validator;

        public UsersController(IUserService userService, IValidator<User> validator)
        {
            _userService = userService;
            _validator = validator;
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            return View(await _userService.GetUserDtosAsync(cancellationToken));
        }

        public async Task<IActionResult> Inactive(CancellationToken cancellationToken)
        {
            return View(await _userService.GetInactiveUserDtosAsync(cancellationToken));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            return View(await _userService.GetByIdAsync(id, cancellationToken));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(User model, CancellationToken cancellationToken)
        {
            User current = await _userService.GetByIdAsync(model.Id, cancellationToken);

            // Password material and token version are never bound from the form.
            current.FirstName = model.FirstName;
            current.LastName = model.LastName;
            current.Email = model.Email.Trim().ToLowerInvariant();
            current.PhoneNumber = model.PhoneNumber;
            current.JobTitle = model.JobTitle;
            current.DepartmentId = model.DepartmentId;
            current.RoleId = model.RoleId;

            if (!await ValidateAsync(_validator, current, cancellationToken))
            {
                return View(current);
            }

            await _userService.UpdateAsync(current, cancellationToken);
            Notify("Kullanıcı güncellendi.");

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _userService.DeactivateAsync(id, cancellationToken);
            Notify("Kullanıcı pasife alındı.");

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id, CancellationToken cancellationToken)
        {
            await _userService.ReactivateAsync(id, cancellationToken);
            Notify("Kullanıcı yeniden aktifleştirildi.");

            return RedirectToAction(nameof(Inactive));
        }
    }
}
