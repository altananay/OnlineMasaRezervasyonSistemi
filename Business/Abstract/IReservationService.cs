using Entity.Concrete;
using Entity.DTOs;

namespace Business.Abstract
{
    public interface IReservationService
    {
        Task<Reservation> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<List<ReservationDto>> GetByUserAsync(int userId, CancellationToken cancellationToken = default);

        Task<List<CalendarEventDto>> GetCalendarEventsAsync(
            DateTime rangeStart,
            DateTime rangeEnd,
            int currentUserId,
            int? officeId = null,
            bool onlyMine = false,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Enforces the overlap, capacity and time-range rules, then persists the
        /// reservation together with its participants.
        /// </summary>
        Task<Reservation> CreateAsync(
            ReservationRequestDto request,
            int ownerUserId,
            CancellationToken cancellationToken = default);

        Task ChangeStatusAsync(int reservationId, int statusId, CancellationToken cancellationToken = default);

        /// <summary>Flips elapsed, still-open reservations to Completed. Called on sign-in.</summary>
        Task<int> CompleteElapsedAsync(int userId, CancellationToken cancellationToken = default);
    }
}
