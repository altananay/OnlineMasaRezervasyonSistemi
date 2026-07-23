using Business.Abstract;
using Microsoft.AspNetCore.Mvc;

namespace WebUI.ViewComponents
{
    public class DepartmentListViewComponent : ViewComponent
    {
        private readonly IDepartmentService _departmentService;

        public DepartmentListViewComponent(IDepartmentService departmentService)
        {
            _departmentService = departmentService;
        }

        public async Task<IViewComponentResult> InvokeAsync(int? selectedId = null)
        {
            ViewBag.SelectedId = selectedId;

            return View(await _departmentService.GetAllAsync());
        }
    }
}
