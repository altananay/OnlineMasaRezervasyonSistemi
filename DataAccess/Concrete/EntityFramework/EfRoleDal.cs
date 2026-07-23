using Core.DataAccess.EntityFramework;
using DataAccess.Abstract;
using Entity.Concrete;

namespace DataAccess.Concrete.EntityFramework
{
    public class EfRoleDal : EfEntityRepositoryBase<Role, ReservationDbContext>, IRoleDal
    {
        public EfRoleDal(ReservationDbContext context) : base(context)
        {
        }
    }
}
