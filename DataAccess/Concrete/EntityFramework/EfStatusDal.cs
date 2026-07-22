using Core.DataAccess.EntityFramework;
using DataAccess.Abstract;
using Entity.Concrete;

namespace DataAccess.Concrete.EntityFramework
{
    public class EfStatusDal : EfEntityRepositoryBase<Status, ReservationDbContext>, IStatusDal
    {
        public EfStatusDal(ReservationDbContext context) : base(context)
        {
        }
    }
}
