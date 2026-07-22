using Microsoft.EntityFrameworkCore;
using Core.DataAccess.EntityFramework;
using DataAccess.Abstract;
using Entity.Concrete;
using Entity.DTOs;

namespace DataAccess.Concrete.EntityFramework
{
    public class EfReservationDal : EfEntityRepositoryBase<Reservation, ReservationDbContext>, IReservationDal
    {
        public EfReservationDal(ReservationDbContext context) : base(context)
        {
        }

        public Task<List<ReservationDto>> GetReservationDtosByUserAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            return Context.Reservations
                .AsNoTracking()
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.StartsAt)
                .Select(r => new ReservationDto
                {
                    Id = r.Id,
                    UserId = r.UserId,
                    UserFullName = r.User.FirstName + " " + r.User.LastName,
                    TableId = r.TableId,
                    TableName = r.Table.Name,
                    OfficeName = r.Table.Office.Name,
                    StartsAt = r.StartsAt,
                    EndsAt = r.EndsAt,
                    StatusId = r.StatusId,
                    StatusName = r.Status.Name,
                    Description = r.Description,
                    CreatedAt = r.CreatedAt,
                    ParticipantCount = r.Participants.Count(p => p.IsActive)
                })
                .ToListAsync(cancellationToken);
        }

        public Task<List<CalendarEventDto>> GetCalendarEventsAsync(
            DateTime rangeStart,
            DateTime rangeEnd,
            int currentUserId,
            int? officeId,
            bool onlyMine,
            CancellationToken cancellationToken = default)
        {
            IQueryable<Reservation> query = Context.Reservations
                .AsNoTracking()
                .Where(r => r.StatusId != Status.Cancelled)
                .Where(r => r.StartsAt < rangeEnd && rangeStart < r.EndsAt);

            if (officeId.HasValue)
            {
                query = query.Where(r => r.Table.OfficeId == officeId.Value);
            }

            if (onlyMine)
            {
                query = query.Where(r =>
                    r.UserId == currentUserId ||
                    r.Participants.Any(p => p.UserId == currentUserId && p.IsActive));
            }

            return query
                .OrderBy(r => r.StartsAt)
                .Select(r => new CalendarEventDto
                {
                    Id = r.Id,
                    Title = r.Table.Name,
                    Start = r.StartsAt,
                    End = r.EndsAt,
                    OfficeName = r.Table.Office.Name,
                    TableName = r.Table.Name,
                    OwnerFullName = r.User.FirstName + " " + r.User.LastName,
                    StatusId = r.StatusId,
                    StatusName = r.Status.Name,
                    Description = r.Description,
                    IsOwn = r.UserId == currentUserId
                })
                .ToListAsync(cancellationToken);
        }

        public Task<bool> HasOverlapAsync(
            int tableId,
            DateTime startsAt,
            DateTime endsAt,
            int? excludeReservationId = null,
            CancellationToken cancellationToken = default)
        {
            // Half-open intervals: [09:00, 10:00) and [10:00, 11:00) do not overlap.
            return Context.Reservations
                .AsNoTracking()
                .Where(r => r.TableId == tableId)
                .Where(r => r.StatusId != Status.Cancelled)
                .Where(r => excludeReservationId == null || r.Id != excludeReservationId.Value)
                .AnyAsync(r => r.StartsAt < endsAt && startsAt < r.EndsAt, cancellationToken);
        }

        public Task<int> CompleteElapsedAsync(
            int userId,
            DateTime now,
            CancellationToken cancellationToken = default)
        {
            return Context.Reservations
                .Where(r => r.UserId == userId)
                .Where(r => r.EndsAt < now)
                .Where(r => r.StatusId == Status.Pending || r.StatusId == Status.Approved)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(r => r.StatusId, Status.Completed),
                    cancellationToken);
        }
    }
}
