using DataAccess.Concrete.EntityFramework;
using Entity.Concrete;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace DataAccess.Tests
{
    public class EfRefreshTokenDalTests : SqliteTestFixture
    {
        private static readonly DateTime Now = new(2026, 7, 23, 12, 0, 0, DateTimeKind.Utc);

        private readonly EfRefreshTokenDal _sut;
        private readonly int _userId;

        public EfRefreshTokenDalTests()
        {
            _sut = new EfRefreshTokenDal(Context);
            _userId = SeedUser(SeedDepartment().Id).Id;
        }

        [Fact]
        public async Task RevokeAllForUserAsync_RevokesOnlyTheUsersLiveTokens()
        {
            SeedToken(_userId, "live-1");
            SeedToken(_userId, "live-2");
            SeedToken(_userId, "already-revoked", revokedAt: Now.AddHours(-1));

            int otherUser = SeedUser(Context.Departments.First().Id, "other@example.com").Id;
            SeedToken(otherUser, "other-users-token");

            await _sut.RevokeAllForUserAsync(_userId, Now);
            Context.ChangeTracker.Clear();

            // Both live tokens of the target user are now revoked at exactly Now.
            (await Context.RefreshTokens.Where(t => t.UserId == _userId && t.RevokedAt == Now).CountAsync())
                .ShouldBe(2);
            // The other user's token is untouched.
            (await Context.RefreshTokens.SingleAsync(t => t.Token == "other-users-token")).RevokedAt
                .ShouldBeNull();
        }

        [Fact]
        public async Task RevokeAllForUserAsync_LeavesAnAlreadyRevokedTimestampUnchanged()
        {
            DateTime original = Now.AddHours(-5);
            SeedToken(_userId, "already-revoked", revokedAt: original);

            await _sut.RevokeAllForUserAsync(_userId, Now);
            Context.ChangeTracker.Clear();

            (await Context.RefreshTokens.SingleAsync()).RevokedAt.ShouldBe(original);
        }

        private void SeedToken(int userId, string token, DateTime? revokedAt = null)
        {
            Context.RefreshTokens.Add(new RefreshToken
            {
                UserId = userId,
                Token = token,
                CreatedAt = Now.AddDays(-1),
                ExpiresAt = Now.AddDays(6),
                RevokedAt = revokedAt
            });
            Context.SaveChanges();
        }
    }

    public class EfReservationParticipantDalTests : SqliteTestFixture
    {
        private readonly EfReservationParticipantDal _sut;
        private readonly int _reservationId;
        private readonly int _userId;

        public EfReservationParticipantDalTests()
        {
            _sut = new EfReservationParticipantDal(Context);

            int departmentId = SeedDepartment().Id;
            int officeId = SeedOffice().Id;
            int tableId = SeedTable(officeId).Id;
            _userId = SeedUser(departmentId).Id;
            _reservationId = SeedReservation(
                _userId, tableId,
                new DateTime(2026, 8, 1, 9, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc)).Id;
        }

        [Fact]
        public async Task AddRangeAsync_PersistsEveryParticipant()
        {
            int guest1 = SeedUser(Context.Departments.First().Id, "g1@example.com").Id;
            int guest2 = SeedUser(Context.Departments.First().Id, "g2@example.com").Id;

            await _sut.AddRangeAsync(
            [
                new ReservationParticipant { ReservationId = _reservationId, UserId = guest1, IsActive = true },
                new ReservationParticipant { ReservationId = _reservationId, UserId = guest2, IsActive = true }
            ]);
            Context.ChangeTracker.Clear();

            List<int> stored = await Context.ReservationParticipants
                .Where(p => p.ReservationId == _reservationId)
                .Select(p => p.UserId)
                .OrderBy(id => id)
                .ToListAsync();

            stored.ShouldBe([guest1, guest2]);
        }

        [Fact]
        public async Task AddRangeAsync_WithNoParticipants_WritesNothing()
        {
            await _sut.AddRangeAsync([]);

            (await Context.ReservationParticipants.CountAsync()).ShouldBe(0);
        }
    }
}
