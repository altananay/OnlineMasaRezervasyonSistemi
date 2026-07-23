using Business.Abstract;
using Business.Exceptions;
using DataAccess.Abstract;
using Entity.Concrete;
using Entity.DTOs;

namespace Business.Concrete
{
    public class UserManager : GenericManager<User>, IUserService
    {
        private readonly IUserDal _userDal;

        public UserManager(IUserDal userDal) : base(userDal)
        {
            _userDal = userDal;
        }

        public Task<List<UserDto>> GetUserDtosAsync(CancellationToken cancellationToken = default)
        {
            return _userDal.GetUserDtosAsync(isActive: true, cancellationToken);
        }

        public Task<List<UserDto>> GetInactiveUserDtosAsync(CancellationToken cancellationToken = default)
        {
            return _userDal.GetUserDtosAsync(isActive: false, cancellationToken);
        }

        public async Task<UserDto> GetUserDtoByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _userDal.GetUserDtoByIdAsync(id, cancellationToken)
                ?? throw new NotFoundException(nameof(User), id);
        }

        public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        {
            return _userDal.GetAsync(u => u.Email == email, cancellationToken);
        }
    }
}
