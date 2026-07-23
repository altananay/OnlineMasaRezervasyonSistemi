using Business.Abstract;
using Entity.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace WebUI.ViewComponents
{
    /// <summary>Multi-select of active users, used to invite reservation participants.</summary>
    public class UserPickerViewComponent : ViewComponent
    {
        private readonly IUserService _userService;

        public UserPickerViewComponent(IUserService userService)
        {
            _userService = userService;
        }

        public async Task<IViewComponentResult> InvokeAsync(IEnumerable<int>? selectedIds = null)
        {
            ViewBag.SelectedIds = selectedIds?.ToHashSet() ?? [];

            List<UserDto> users = await _userService.GetUserDtosAsync();

            return View(users);
        }
    }
}
