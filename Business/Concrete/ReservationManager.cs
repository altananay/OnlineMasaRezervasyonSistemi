using Business.Abstract;
using Business.Exceptions;
using DataAccess.Abstract;
using Entity.Concrete;
using Entity.DTOs;

namespace Business.Concrete
{
    public class ReservationManager : IReservationService
    {
        private readonly IReservationDal _reservationDal;
        private readonly IReservationParticipantDal _participantDal;
        private readonly ITableDal _tableDal;
        private readonly TimeProvider _timeProvider;

        public ReservationManager(
            IReservationDal reservationDal,
            IReservationParticipantDal participantDal,
            ITableDal tableDal,
            TimeProvider timeProvider)
        {
            _reservationDal = reservationDal;
            _participantDal = participantDal;
            _tableDal = tableDal;
            _timeProvider = timeProvider;
        }

        public async Task<Reservation> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _reservationDal.GetAsync(r => r.Id == id, cancellationToken)
                ?? throw new NotFoundException(nameof(Reservation), id);
        }

        public Task<List<ReservationDto>> GetByUserAsync(int userId, CancellationToken cancellationToken = default)
        {
            return _reservationDal.GetReservationDtosByUserAsync(userId, cancellationToken);
        }

        public Task<List<CalendarEventDto>> GetCalendarEventsAsync(
            DateTime rangeStart,
            DateTime rangeEnd,
            int currentUserId,
            int? officeId = null,
            bool onlyMine = false,
            CancellationToken cancellationToken = default)
        {
            return _reservationDal.GetCalendarEventsAsync(
                rangeStart, rangeEnd, currentUserId, officeId, onlyMine, cancellationToken);
        }

        public async Task<Reservation> CreateAsync(
            ReservationRequestDto request,
            int ownerUserId,
            CancellationToken cancellationToken = default)
        {
            DateTime now = _timeProvider.GetLocalNow().DateTime;

            if (request.EndsAt <= request.StartsAt)
            {
                throw new ConflictException(
                    "Reservation end must be later than its start.", "Error_EndBeforeStart");
            }

            if (request.StartsAt < now)
            {
                throw new ConflictException(
                    "A reservation cannot start in the past.", "Error_StartInPast");
            }

            Table table = await _tableDal.GetAsync(t => t.Id == request.TableId, cancellationToken)
                ?? throw new NotFoundException(nameof(Table), request.TableId);

            if (!table.IsActive)
            {
                throw new ConflictException("The selected table is not available.", "Error_TableInactive");
            }

            // The owner occupies a seat as well.
            int[] participantIds = request.ParticipantUserIds
                .Where(id => id != ownerUserId)
                .Distinct()
                .ToArray();

            int seatsNeeded = participantIds.Length + 1;

            if (seatsNeeded > table.Capacity)
            {
                throw new ConflictException(
                    $"The table seats {table.Capacity}, but {seatsNeeded} are needed.",
                    "Error_CapacityExceeded",
                    table.Capacity,
                    seatsNeeded);
            }

            bool overlaps = await _reservationDal.HasOverlapAsync(
                request.TableId, request.StartsAt, request.EndsAt, cancellationToken: cancellationToken);

            if (overlaps)
            {
                throw new ConflictException(
                    "The table is already reserved for part of that period.", "Error_ReservationOverlap");
            }

            var reservation = new Reservation
            {
                UserId = ownerUserId,
                TableId = request.TableId,
                StartsAt = request.StartsAt,
                EndsAt = request.EndsAt,
                StatusId = Status.Pending,
                Description = request.Description,
                CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
            };

            await _reservationDal.AddAsync(reservation, cancellationToken);

            if (participantIds.Length > 0)
            {
                await _participantDal.AddRangeAsync(
                    participantIds.Select(id => new ReservationParticipant
                    {
                        ReservationId = reservation.Id,
                        UserId = id,
                        IsActive = true
                    }),
                    cancellationToken);
            }

            return reservation;
        }

        /// <summary>Statuses are seeded and fixed, so an id outside this set is never valid.</summary>
        private static readonly int[] ValidStatusIds =
        [
            Status.Pending, Status.Approved, Status.Cancelled, Status.Completed
        ];

        public async Task ChangeStatusAsync(
            int reservationId,
            int statusId,
            CancellationToken cancellationToken = default)
        {
            // Guard the foreign key before it reaches the database: an unvalidated id would
            // otherwise surface as an opaque FK-violation 500 instead of a clear 404.
            if (!ValidStatusIds.Contains(statusId))
            {
                throw new NotFoundException(nameof(Status), statusId);
            }

            Reservation reservation = await GetByIdAsync(reservationId, cancellationToken);
            reservation.StatusId = statusId;

            await _reservationDal.UpdateAsync(reservation, cancellationToken);
        }

        public Task<int> CompleteElapsedAsync(int userId, CancellationToken cancellationToken = default)
        {
            return _reservationDal.CompleteElapsedAsync(
                userId, _timeProvider.GetLocalNow().DateTime, cancellationToken);
        }
    }
}
