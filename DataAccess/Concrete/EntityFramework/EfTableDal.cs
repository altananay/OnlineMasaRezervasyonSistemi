using Microsoft.EntityFrameworkCore;
using Core.DataAccess.EntityFramework;
using DataAccess.Abstract;
using Entity.Concrete;
using Entity.DTOs;

namespace DataAccess.Concrete.EntityFramework
{
    public class EfTableDal : EfEntityRepositoryBase<Table, ReservationDbContext>, ITableDal
    {
        public EfTableDal(ReservationDbContext context) : base(context)
        {
        }

        public Task<List<TableDto>> GetTableDtosAsync(bool isActive, CancellationToken cancellationToken = default)
        {
            return Context.Tables
                .AsNoTracking()
                .Where(t => t.IsActive == isActive)
                .OrderBy(t => t.Office.Name).ThenBy(t => t.Name)
                .Select(t => new TableDto
                {
                    Id = t.Id,
                    OfficeId = t.OfficeId,
                    OfficeName = t.Office.Name,
                    Name = t.Name,
                    Code = t.Code,
                    Capacity = t.Capacity,
                    IsActive = t.IsActive
                })
                .ToListAsync(cancellationToken);
        }
    }
}
