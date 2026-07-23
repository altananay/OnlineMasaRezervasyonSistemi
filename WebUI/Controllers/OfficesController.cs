using Business.Abstract;
using Entity.Concrete;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebUI.Controllers
{
    [Authorize(Roles = Role.Admin)]
    public class OfficesController : AppController
    {
        private readonly IOfficeService _officeService;
        private readonly IValidator<Office> _validator;

        public OfficesController(IOfficeService officeService, IValidator<Office> validator)
        {
            _officeService = officeService;
            _validator = validator;
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            return View(await _officeService.GetAllAsync(cancellationToken));
        }

        public async Task<IActionResult> Inactive(CancellationToken cancellationToken)
        {
            return View(await _officeService.GetInactiveAsync(cancellationToken));
        }

        [HttpGet]
        public IActionResult Create() => View(new Office());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Office model, CancellationToken cancellationToken)
        {
            if (!await ValidateAsync(_validator, model, cancellationToken))
            {
                return View(model);
            }

            await _officeService.AddAsync(model, cancellationToken);
            Notify("Ofis eklendi.");

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            return View(await _officeService.GetByIdAsync(id, cancellationToken));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Office model, CancellationToken cancellationToken)
        {
            if (!await ValidateAsync(_validator, model, cancellationToken))
            {
                return View(model);
            }

            await _officeService.UpdateAsync(model, cancellationToken);
            Notify("Ofis güncellendi.");

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _officeService.DeactivateAsync(id, cancellationToken);
            Notify("Ofis pasife alındı.");

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id, CancellationToken cancellationToken)
        {
            await _officeService.ReactivateAsync(id, cancellationToken);
            Notify("Ofis yeniden aktifleştirildi.");

            return RedirectToAction(nameof(Inactive));
        }
    }
}
