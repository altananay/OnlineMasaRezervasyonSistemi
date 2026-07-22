using Entity.Concrete;
using Entity.DTOs;

namespace Business.Abstract
{
    public interface IUserService : IGenericService<User>
    {
        Task<List<UserDto>> GetUserDtosAsync(CancellationToken cancellationToken = default);

        Task<List<UserDto>> GetInactiveUserDtosAsync(CancellationToken cancellationToken = default);

        Task<UserDto> GetUserDtoByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    }
}
