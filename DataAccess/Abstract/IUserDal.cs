using Core.DataAccess;
using Entity.Concrete;
using Entity.DTOs;

namespace DataAccess.Abstract
{
    public interface IUserDal : IEntityRepository<User>
    {
        Task<List<UserDto>> GetUserDtosAsync(bool isActive, CancellationToken cancellationToken = default);

        Task<UserDto?> GetUserDtoByIdAsync(int id, CancellationToken cancellationToken = default);

        /// <summary>Loads the user together with its Role, for token generation.</summary>
        Task<User?> GetWithRoleByEmailAsync(string email, CancellationToken cancellationToken = default);

        Task<User?> GetWithRoleByIdAsync(int id, CancellationToken cancellationToken = default);
    }
}
