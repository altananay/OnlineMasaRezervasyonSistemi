using Business.Abstract;
using Entity.Concrete;
using Entity.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebUI.Controllers
{
    [Authorize(Roles = Role.Admin)]
    public class TablesController : AppController
    {
        private readonly ITableService _tableService;
        private readonly IValidator<TableRequestDto> _validator;

        public TablesController(ITableService tableService, IValidator<TableRequestDto> validator)
        {
            _tableService = tableService;
            _validator = validator;
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            return View(await _tableService.GetTableDtosAsync(cancellationToken));
        }

        public async Task<IActionResult> Inactive(CancellationToken cancellationToken)
        {
            return View(await _tableService.GetInactiveTableDtosAsync(cancellationToken));
        }

        [HttpGet]
        public IActionResult Create() => View(new TableRequestDto { Capacity = 4 });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TableRequestDto model, CancellationToken cancellationToken)
        {
            if (!await ValidateAsync(_validator, model, cancellationToken))
            {
                return View(model);
            }

            await _tableService.AddAsync(new Table
            {
                OfficeId = model.OfficeId,
                Name = model.Name,
                Code = model.Code,
                Capacity = model.Capacity,
                IsActive = true
            }, cancellationToken);
            Notify("Masa eklendi.");

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            Table table = await _tableService.GetByIdAsync(id, cancellationToken);

            return View(new TableRequestDto
            {
                Id = table.Id,
                OfficeId = table.OfficeId,
                Name = table.Name,
                Code = table.Code,
                Capacity = table.Capacity
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(TableRequestDto model, CancellationToken cancellationToken)
        {
            if (!await ValidateAsync(_validator, model, cancellationToken))
            {
                return View(model);
            }

            // Load the stored row and copy only the editable fields, so IsActive and any
            // other server-owned state survive the round trip.
            Table table = await _tableService.GetByIdAsync(model.Id, cancellationToken);
            table.OfficeId = model.OfficeId;
            table.Name = model.Name;
            table.Code = model.Code;
            table.Capacity = model.Capacity;

            await _tableService.UpdateAsync(table, cancellationToken);
            Notify("Masa güncellendi.");

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _tableService.DeactivateAsync(id, cancellationToken);
            Notify("Masa pasife alındı.");

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id, CancellationToken cancellationToken)
        {
            await _tableService.ReactivateAsync(id, cancellationToken);
            Notify("Masa yeniden aktifleştirildi.");

            return RedirectToAction(nameof(Inactive));
        }
    }
}
