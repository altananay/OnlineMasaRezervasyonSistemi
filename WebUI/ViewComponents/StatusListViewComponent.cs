using Business.Abstract;
using Microsoft.AspNetCore.Mvc;

namespace WebUI.ViewComponents
{
    public class StatusListViewComponent : ViewComponent
    {
        private readonly IStatusService _statusService;

        public StatusListViewComponent(IStatusService statusService)
        {
            _statusService = statusService;
        }

        public async Task<IViewComponentResult> InvokeAsync(int? selectedId = null)
        {
            ViewBag.SelectedId = selectedId;

            return View(await _statusService.GetAllAsync());
        }
    }
}
