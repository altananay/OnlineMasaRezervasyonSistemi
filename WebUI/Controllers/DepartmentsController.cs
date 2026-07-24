using Business.Abstract;
using Entity.Concrete;
using Entity.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebUI.Controllers
{
    [Authorize(Roles = Role.Admin)]
    public class DepartmentsController : AppController
    {
        private readonly IDepartmentService _departmentService;
        private readonly IValidator<DepartmentRequestDto> _validator;

        public DepartmentsController(IDepartmentService departmentService, IValidator<DepartmentRequestDto> validator)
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
        public IActionResult Create() => View(new DepartmentRequestDto());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DepartmentRequestDto model, CancellationToken cancellationToken)
        {
            if (!await ValidateAsync(_validator, model, cancellationToken))
            {
                return View(model);
            }

            await _departmentService.AddAsync(
                new Department { Name = model.Name, IsActive = true }, cancellationToken);
            Notify("Departman eklendi.");

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            Department department = await _departmentService.GetByIdAsync(id, cancellationToken);

            return View(new DepartmentRequestDto { Id = department.Id, Name = department.Name });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(DepartmentRequestDto model, CancellationToken cancellationToken)
        {
            if (!await ValidateAsync(_validator, model, cancellationToken))
            {
                return View(model);
            }

            Department department = await _departmentService.GetByIdAsync(model.Id, cancellationToken);
            department.Name = model.Name;

            await _departmentService.UpdateAsync(department, cancellationToken);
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
