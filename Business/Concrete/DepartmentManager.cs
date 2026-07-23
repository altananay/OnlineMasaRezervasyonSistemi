using Business.Abstract;
using DataAccess.Abstract;
using Entity.Concrete;

namespace Business.Concrete
{
    public class DepartmentManager : GenericManager<Department>, IDepartmentService
    {
        public DepartmentManager(IDepartmentDal departmentDal) : base(departmentDal)
        {
        }
    }
}
