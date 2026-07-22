using Core.DataAccess.EntityFramework;
using DataAccess.Abstract;
using Entity.Concrete;

namespace DataAccess.Concrete.EntityFramework
{
    public class EfDepartmentDal : EfEntityRepositoryBase<Department, ReservationDbContext>, IDepartmentDal
    {
        public EfDepartmentDal(ReservationDbContext context) : base(context)
        {
        }
    }
}
