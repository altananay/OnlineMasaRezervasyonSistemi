using Microsoft.EntityFrameworkCore;
using Core.DataAccess.EntityFramework;
using DataAccess.Abstract;
using Entity.Concrete;

namespace DataAccess.Concrete.EntityFramework
{
    public class EfRefreshTokenDal : EfEntityRepositoryBase<RefreshToken, ReservationDbContext>, IRefreshTokenDal
    {
        public EfRefreshTokenDal(ReservationDbContext context) : base(context)
        {
        }

        public Task RevokeAllForUserAsync(
            int userId,
            DateTime revokedAtUtc,
            CancellationToken cancellationToken = default)
        {
            return Context.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(t => t.RevokedAt, revokedAtUtc),
                    cancellationToken);
        }
    }
}
