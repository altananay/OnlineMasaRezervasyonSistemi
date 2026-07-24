using Business.Abstract;
using Entity.Concrete;
using Entity.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebUI.Controllers
{
    [Authorize(Roles = Role.Admin)]
    public class OfficesController : AppController
    {
        private readonly IOfficeService _officeService;
        private readonly IValidator<OfficeRequestDto> _validator;

        public OfficesController(IOfficeService officeService, IValidator<OfficeRequestDto> validator)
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
        public IActionResult Create() => View(new OfficeRequestDto());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(OfficeRequestDto model, CancellationToken cancellationToken)
        {
            if (!await ValidateAsync(_validator, model, cancellationToken))
            {
                return View(model);
            }

            await _officeService.AddAsync(new Office { Name = model.Name, IsActive = true }, cancellationToken);
            Notify("Ofis eklendi.");

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            Office office = await _officeService.GetByIdAsync(id, cancellationToken);

            return View(new OfficeRequestDto { Id = office.Id, Name = office.Name });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(OfficeRequestDto model, CancellationToken cancellationToken)
        {
            if (!await ValidateAsync(_validator, model, cancellationToken))
            {
                return View(model);
            }

            Office office = await _officeService.GetByIdAsync(model.Id, cancellationToken);
            office.Name = model.Name;

            await _officeService.UpdateAsync(office, cancellationToken);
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
