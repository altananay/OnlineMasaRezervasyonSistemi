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

        public override async Task DeactivateAsync(int id, CancellationToken cancellationToken = default)
        {
            await EnsureNotRemovingLastAdminAsync(
                id, willRemainAdmin: true, willRemainActive: false, cancellationToken);

            await base.DeactivateAsync(id, cancellationToken);
        }

        public override async Task UpdateAsync(User entity, CancellationToken cancellationToken = default)
        {
            await EnsureNotRemovingLastAdminAsync(
                entity.Id, entity.RoleId == Role.AdminId, entity.IsActive, cancellationToken);

            await base.UpdateAsync(entity, cancellationToken);
        }

        /// <summary>
        /// Rejects a change that would leave the system with no active administrator —
        /// deactivating the last admin, or demoting them out of the Admin role.
        /// </summary>
        private async Task EnsureNotRemovingLastAdminAsync(
            int userId,
            bool willRemainAdmin,
            bool willRemainActive,
            CancellationToken cancellationToken)
        {
            // The change keeps this user as an active admin, so it cannot remove the last one.
            if (willRemainAdmin && willRemainActive)
            {
                return;
            }

            User? current = await _userDal.GetAsync(u => u.Id == userId, cancellationToken);

            // Only relevant when this user is currently an active administrator.
            if (current is null || current.RoleId != Role.AdminId || !current.IsActive)
            {
                return;
            }

            if (await _userDal.CountActiveAdminsAsync(cancellationToken) <= 1)
            {
                throw new ConflictException(
                    "The last active administrator cannot be demoted or deactivated.", "Error_LastAdmin");
            }
        }
    }
}
