using Core.DataAccess.EntityFramework;
using DataAccess.Abstract;
using Entity.Concrete;

namespace DataAccess.Concrete.EntityFramework
{
    public class EfReservationParticipantDal
        : EfEntityRepositoryBase<ReservationParticipant, ReservationDbContext>, IReservationParticipantDal
    {
        public EfReservationParticipantDal(ReservationDbContext context) : base(context)
        {
        }

        public async Task AddRangeAsync(
            IEnumerable<ReservationParticipant> participants,
            CancellationToken cancellationToken = default)
        {
            await Context.ReservationParticipants.AddRangeAsync(participants, cancellationToken);
            await Context.SaveChangesAsync(cancellationToken);
        }
    }
}
