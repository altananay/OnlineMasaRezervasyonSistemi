using Business.Abstract;
using Entity.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebUI.Extensions;

namespace WebUI.Controllers
{
    [Authorize]
    public class CalendarController : AppController
    {
        private readonly IReservationService _reservationService;
        private readonly IOfficeService _officeService;

        public CalendarController(IReservationService reservationService, IOfficeService officeService)
        {
            _reservationService = reservationService;
            _officeService = officeService;
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            ViewBag.Offices = await _officeService.GetAllAsync(cancellationToken);

            return View();
        }

        /// <summary>
        /// Event source for FullCalendar. It calls this with the visible window every
        /// time the user moves between weeks.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Events(
            DateTime start,
            DateTime end,
            int? officeId = null,
            bool onlyMine = false,
            CancellationToken cancellationToken = default)
        {
            List<CalendarEventDto> events = await _reservationService.GetCalendarEventsAsync(
                start, end, User.GetRequiredUserId(), officeId, onlyMine, cancellationToken);

            return Json(events.Select(e => new
            {
                id = e.Id,
                title = e.TableName,
                start = e.Start.ToString("s"),
                end = e.End.ToString("s"),
                extendedProps = new
                {
                    officeName = e.OfficeName,
                    tableName = e.TableName,
                    owner = e.OwnerFullName,
                    statusId = e.StatusId,
                    statusName = e.StatusName,
                    description = e.Description,
                    isOwn = e.IsOwn
                }
            }));
        }
    }
}
