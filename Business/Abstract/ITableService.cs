using Entity.Concrete;
using Entity.DTOs;

namespace Business.Abstract
{
    public interface ITableService : IGenericService<Table>
    {
        Task<List<TableDto>> GetTableDtosAsync(CancellationToken cancellationToken = default);

        Task<List<TableDto>> GetInactiveTableDtosAsync(CancellationToken cancellationToken = default);

        Task<List<Table>> GetByOfficeIdAsync(int officeId, CancellationToken cancellationToken = default);
    }
}
