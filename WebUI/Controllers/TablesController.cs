using Business.Abstract;
using Entity.Concrete;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebUI.Controllers
{
    [Authorize(Roles = Role.Admin)]
    public class TablesController : AppController
    {
        private readonly ITableService _tableService;
        private readonly IValidator<Table> _validator;

        public TablesController(ITableService tableService, IValidator<Table> validator)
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
        public IActionResult Create() => View(new Table { Capacity = 4 });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Table model, CancellationToken cancellationToken)
        {
            if (!await ValidateAsync(_validator, model, cancellationToken))
            {
                return View(model);
            }

            await _tableService.AddAsync(model, cancellationToken);
            Notify("Masa eklendi.");

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            return View(await _tableService.GetByIdAsync(id, cancellationToken));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Table model, CancellationToken cancellationToken)
        {
            if (!await ValidateAsync(_validator, model, cancellationToken))
            {
                return View(model);
            }

            await _tableService.UpdateAsync(model, cancellationToken);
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
