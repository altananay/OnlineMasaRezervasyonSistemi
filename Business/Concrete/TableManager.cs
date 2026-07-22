using Business.Abstract;
using DataAccess.Abstract;
using Entity.Concrete;
using Entity.DTOs;

namespace Business.Concrete
{
    public class TableManager : GenericManager<Table>, ITableService
    {
        private readonly ITableDal _tableDal;

        public TableManager(ITableDal tableDal) : base(tableDal)
        {
            _tableDal = tableDal;
        }

        public Task<List<TableDto>> GetTableDtosAsync(CancellationToken cancellationToken = default)
        {
            return _tableDal.GetTableDtosAsync(isActive: true, cancellationToken);
        }

        public Task<List<TableDto>> GetInactiveTableDtosAsync(CancellationToken cancellationToken = default)
        {
            return _tableDal.GetTableDtosAsync(isActive: false, cancellationToken);
        }

        public Task<List<Table>> GetByOfficeIdAsync(int officeId, CancellationToken cancellationToken = default)
        {
            return _tableDal.GetAllAsync(t => t.OfficeId == officeId && t.IsActive, cancellationToken);
        }
    }
}
