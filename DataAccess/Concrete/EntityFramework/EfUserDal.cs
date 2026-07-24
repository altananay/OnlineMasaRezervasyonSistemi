using Microsoft.EntityFrameworkCore;
using Core.DataAccess.EntityFramework;
using DataAccess.Abstract;
using Entity.Concrete;
using Entity.DTOs;

namespace DataAccess.Concrete.EntityFramework
{
    public class EfUserDal : EfEntityRepositoryBase<User, ReservationDbContext>, IUserDal
    {
        public EfUserDal(ReservationDbContext context) : base(context)
        {
        }

        public Task<List<UserDto>> GetUserDtosAsync(bool isActive, CancellationToken cancellationToken = default)
        {
            return ProjectToDto(Context.Users.Where(u => u.IsActive == isActive))
                .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
                .ToListAsync(cancellationToken);
        }

        public Task<UserDto?> GetUserDtoByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return ProjectToDto(Context.Users.Where(u => u.Id == id))
                .FirstOrDefaultAsync(cancellationToken);
        }

        public Task<User?> GetWithRoleByEmailAsync(string email, CancellationToken cancellationToken = default)
        {
            return Context.Users
                .AsNoTracking()
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        }

        public Task<User?> GetWithRoleByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return Context.Users
                .AsNoTracking()
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        }

        public Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken = default)
        {
            return Context.Users
                .AsNoTracking()
                .CountAsync(u => u.IsActive && u.RoleId == Role.AdminId, cancellationToken);
        }

        private static IQueryable<UserDto> ProjectToDto(IQueryable<User> users)
        {
            return users
                .AsNoTracking()
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Email = u.Email,
                    PhoneNumber = u.PhoneNumber,
                    JobTitle = u.JobTitle,
                    DepartmentId = u.DepartmentId,
                    DepartmentName = u.Department.Name,
                    RoleName = u.Role.Name
                });
        }
    }
}
