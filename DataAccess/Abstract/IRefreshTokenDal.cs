using Core.DataAccess;
using Entity.Concrete;

namespace DataAccess.Abstract
{
    public interface IRefreshTokenDal : IEntityRepository<RefreshToken>
    {
        /// <summary>Revokes every non-revoked token of the user in a single round trip.</summary>
        Task RevokeAllForUserAsync(
            int userId,
            DateTime revokedAtUtc,
            CancellationToken cancellationToken = default);
    }
}
