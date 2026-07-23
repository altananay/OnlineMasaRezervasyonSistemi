using Core.DataAccess;
using Entity.Concrete;
using Entity.DTOs;

namespace DataAccess.Abstract
{
    public interface ITableDal : IEntityRepository<Table>
    {
        Task<List<TableDto>> GetTableDtosAsync(bool isActive, CancellationToken cancellationToken = default);
    }
}
