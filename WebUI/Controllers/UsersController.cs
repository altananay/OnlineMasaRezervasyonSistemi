using Business.Abstract;
using Business.Exceptions;
using Entity.Concrete;
using Entity.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebUI.Controllers
{
    [Authorize(Roles = Role.Admin)]
    public class UsersController : AppController
    {
        private readonly IUserService _userService;
        private readonly IValidator<UserEditRequestDto> _validator;

        public UsersController(IUserService userService, IValidator<UserEditRequestDto> validator)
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
            User user = await _userService.GetByIdAsync(id, cancellationToken);

            return View(new UserEditRequestDto
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                JobTitle = user.JobTitle,
                DepartmentId = user.DepartmentId,
                RoleId = user.RoleId
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(UserEditRequestDto model, CancellationToken cancellationToken)
        {
            if (!await ValidateAsync(_validator, model, cancellationToken))
            {
                return View(model);
            }

            // The request DTO has no password, salt, token-version or IsActive fields, so
            // those cannot be reached from a crafted form; only the editable ones are copied.
            User current = await _userService.GetByIdAsync(model.Id, cancellationToken);
            current.FirstName = model.FirstName;
            current.LastName = model.LastName;
            current.Email = model.Email.Trim().ToLowerInvariant();
            current.PhoneNumber = model.PhoneNumber;
            current.JobTitle = model.JobTitle;
            current.DepartmentId = model.DepartmentId;
            current.RoleId = model.RoleId;

            try
            {
                await _userService.UpdateAsync(current, cancellationToken);
            }
            catch (BusinessException exception)
            {
                // e.g. demoting the last active administrator.
                AddBusinessError(exception);
                return View(model);
            }

            Notify("Kullanıcı güncellendi.");

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            try
            {
                await _userService.DeactivateAsync(id, cancellationToken);
            }
            catch (BusinessException exception)
            {
                // e.g. deactivating the last active administrator.
                Notify(Infrastructure.GlobalExceptionHandler.Describe(exception), "danger");
                return RedirectToAction(nameof(Index));
            }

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
