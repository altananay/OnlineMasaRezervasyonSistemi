using Core.DataAccess.EntityFramework;
using DataAccess.Abstract;
using Entity.Concrete;

namespace DataAccess.Concrete.EntityFramework
{
    public class EfOfficeDal : EfEntityRepositoryBase<Office, ReservationDbContext>, IOfficeDal
    {
        public EfOfficeDal(ReservationDbContext context) : base(context)
        {
        }
    }
}
