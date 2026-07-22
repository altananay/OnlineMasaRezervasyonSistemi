using Core.DataAccess;
using Entity.Concrete;

namespace DataAccess.Abstract
{
    public interface IReservationParticipantDal : IEntityRepository<ReservationParticipant>
    {
        Task AddRangeAsync(
            IEnumerable<ReservationParticipant> participants,
            CancellationToken cancellationToken = default);
    }
}
