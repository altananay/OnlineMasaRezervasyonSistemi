using Core.DataAccess;
using Entity.Concrete;
using Entity.DTOs;

namespace DataAccess.Abstract
{
    public interface IReservationDal : IEntityRepository<Reservation>
    {
        Task<List<ReservationDto>> GetReservationDtosByUserAsync(
            int userId,
            CancellationToken cancellationToken = default);

        Task<List<CalendarEventDto>> GetCalendarEventsAsync(
            DateTime rangeStart,
            DateTime rangeEnd,
            int currentUserId,
            int? officeId,
            bool onlyMine,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// True when the table already has a non-cancelled reservation whose time
        /// window intersects [startsAt, endsAt). Touching intervals do not overlap.
        /// </summary>
        Task<bool> HasOverlapAsync(
            int tableId,
            DateTime startsAt,
            DateTime endsAt,
            int? excludeReservationId = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Moves the user's Pending/Approved reservations whose end time has passed to
        /// Completed. Returns the number of affected rows.
        /// </summary>
        Task<int> CompleteElapsedAsync(
            int userId,
            DateTime now,
            CancellationToken cancellationToken = default);
    }
}
