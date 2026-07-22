using Business.Abstract;
using Entity.Concrete;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebUI.Controllers
{
    [Authorize(Roles = Role.Admin)]
    public class DepartmentsController : AppController
    {
        private readonly IDepartmentService _departmentService;
        private readonly IValidator<Department> _validator;

        public DepartmentsController(IDepartmentService departmentService, IValidator<Department> validator)
        {
            _departmentService = departmentService;
            _validator = validator;
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            return View(await _departmentService.GetAllAsync(cancellationToken));
        }

        public async Task<IActionResult> Inactive(CancellationToken cancellationToken)
        {
            return View(await _departmentService.GetInactiveAsync(cancellationToken));
        }

        [HttpGet]
        public IActionResult Create() => View(new Department());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Department model, CancellationToken cancellationToken)
        {
            if (!await ValidateAsync(_validator, model, cancellationToken))
            {
                return View(model);
            }

            await _departmentService.AddAsync(model, cancellationToken);
            Notify("Departman eklendi.");

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            return View(await _departmentService.GetByIdAsync(id, cancellationToken));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Department model, CancellationToken cancellationToken)
        {
            if (!await ValidateAsync(_validator, model, cancellationToken))
            {
                return View(model);
            }

            await _departmentService.UpdateAsync(model, cancellationToken);
            Notify("Departman güncellendi.");

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _departmentService.DeactivateAsync(id, cancellationToken);
            Notify("Departman pasife alındı.");

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id, CancellationToken cancellationToken)
        {
            await _departmentService.ReactivateAsync(id, cancellationToken);
            Notify("Departman yeniden aktifleştirildi.");

            return RedirectToAction(nameof(Inactive));
        }
    }
}
