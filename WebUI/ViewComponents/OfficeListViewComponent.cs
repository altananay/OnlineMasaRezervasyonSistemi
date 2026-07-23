using Business.Abstract;
using Microsoft.AspNetCore.Mvc;

namespace WebUI.ViewComponents
{
    public class OfficeListViewComponent : ViewComponent
    {
        private readonly IOfficeService _officeService;

        public OfficeListViewComponent(IOfficeService officeService)
        {
            _officeService = officeService;
        }

        public async Task<IViewComponentResult> InvokeAsync(int? selectedId = null)
        {
            ViewBag.SelectedId = selectedId;

            return View(await _officeService.GetAllAsync());
        }
    }
}
