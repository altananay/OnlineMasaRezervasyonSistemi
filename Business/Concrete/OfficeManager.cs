using Business.Abstract;
using DataAccess.Abstract;
using Entity.Concrete;

namespace Business.Concrete
{
    public class OfficeManager : GenericManager<Office>, IOfficeService
    {
        public OfficeManager(IOfficeDal officeDal) : base(officeDal)
        {
        }
    }
}
