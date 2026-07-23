using Business.Abstract;
using Business.Exceptions;
using Entity.Concrete;
using Entity.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebUI.Authorization;
using WebUI.Extensions;

namespace WebUI.Controllers
{
    [Authorize]
    public class ReservationsController : AppController
    {
        private readonly IReservationService _reservationService;
        private readonly ITableService _tableService;
        private readonly IAuthorizationService _authorizationService;
        private readonly IValidator<ReservationRequestDto> _validator;

        public ReservationsController(
            IReservationService reservationService,
            ITableService tableService,
            IAuthorizationService authorizationService,
            IValidator<ReservationRequestDto> validator)
        {
            _reservationService = reservationService;
            _tableService = tableService;
            _authorizationService = authorizationService;
            _validator = validator;
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            List<ReservationDto> mine = await _reservationService.GetByUserAsync(
                User.GetRequiredUserId(), cancellationToken);

            return View(mine);
        }

        [HttpGet]
        public IActionResult Create(DateTime? startsAt = null, DateTime? endsAt = null)
        {
            // Pre-filled when the user clicks an empty slot on the calendar.
            return View(new ReservationRequestDto
            {
                StartsAt = startsAt ?? DateTime.Now.Date.AddHours(9),
                EndsAt = endsAt ?? DateTime.Now.Date.AddHours(10)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            ReservationRequestDto model,
            CancellationToken cancellationToken)
        {
            if (!await ValidateAsync(_validator, model, cancellationToken))
            {
                return View(model);
            }

            try
            {
                await _reservationService.CreateAsync(model, User.GetRequiredUserId(), cancellationToken);
            }
            catch (BusinessException exception)
            {
                AddBusinessError(exception);
                return View(model);
            }

            Notify("Rezervasyon oluşturuldu.");

            return RedirectToAction("Index", "Calendar");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(
            int id,
            int statusId,
            CancellationToken cancellationToken)
        {
            IActionResult? denied = await GuardOwnershipAsync(id, cancellationToken);

            if (denied is not null)
            {
                return denied;
            }

            await _reservationService.ChangeStatusAsync(id, statusId, cancellationToken);
            Notify("Rezervasyon durumu güncellendi.");

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
        {
            IActionResult? denied = await GuardOwnershipAsync(id, cancellationToken);

            if (denied is not null)
            {
                return denied;
            }

            await _reservationService.ChangeStatusAsync(id, Status.Cancelled, cancellationToken);
            Notify("Rezervasyon iptal edildi.");

            return RedirectToAction(nameof(Index));
        }

        /// <summary>Feeds the table dropdown on the reservation form.</summary>
        [HttpGet]
        public async Task<IActionResult> TablesByOffice(int officeId, CancellationToken cancellationToken)
        {
            List<Table> tables = await _tableService.GetByOfficeIdAsync(officeId, cancellationToken);

            return Json(tables.Select(t => new { t.Id, t.Name, t.Code, t.Capacity }));
        }

        /// <summary>
        /// Returns a result to short-circuit with when the caller may not touch the
        /// reservation, or null when the policy allows it.
        /// </summary>
        private async Task<IActionResult?> GuardOwnershipAsync(int id, CancellationToken cancellationToken)
        {
            Reservation reservation = await _reservationService.GetByIdAsync(id, cancellationToken);

            AuthorizationResult result = await _authorizationService.AuthorizeAsync(
                User, reservation, AuthPolicies.ReservationOwner);

            return result.Succeeded ? null : Forbid();
        }
    }
}
