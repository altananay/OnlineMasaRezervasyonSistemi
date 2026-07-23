using System.Linq.Expressions;
using Business.Concrete;
using Business.Exceptions;
using Business.Tests.TestSupport;
using Core.Security.Hashing;
using Core.Security.Jwt;
using DataAccess.Abstract;
using Entity.Concrete;
using Entity.DTOs;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Business.Tests.Concrete
{
    public class AuthManagerTests
    {
        private static readonly DateTime Now = new(2026, 7, 23, 12, 0, 0, DateTimeKind.Utc);

        private readonly IUserDal _userDal = Substitute.For<IUserDal>();
        private readonly IRefreshTokenDal _refreshTokenDal = Substitute.For<IRefreshTokenDal>();
        private readonly IPasswordHasher _hasher = new Pbkdf2PasswordHasher();
        private readonly ITokenHelper _tokenHelper = Substitute.For<ITokenHelper>();
        private readonly FixedTimeProvider _time = new(Now);
        private readonly AuthManager _sut;

        public AuthManagerTests()
        {
            _tokenHelper.CreateAccessToken(Arg.Any<TokenSubject>())
                .Returns(new AccessToken("access-token", Now.AddMinutes(15)));
            _tokenHelper.CreateRefreshToken().Returns(_ => Guid.NewGuid().ToString("N"));

            var options = new JwtOptions
            {
                Issuer = "i",
                Audience = "a",
                SigningKey = "signing-key-long-enough-for-hmac-sha256-algorithm",
                AccessTokenMinutes = 15,
                RefreshTokenDays = 7
            };

            _sut = new AuthManager(
                _userDal,
                _refreshTokenDal,
                _hasher,
                _tokenHelper,
                Microsoft.Extensions.Options.Options.Create(options),
                _time);
        }

        // ---------- login ----------

        [Fact]
        public async Task LoginAsync_ReturnsTokens_ForCorrectCredentials()
        {
            GivenUser("ayse@example.com", "Str0ngPass!");

            AuthTokensDto tokens = await _sut.LoginAsync(
                new LoginDto { Email = "ayse@example.com", Password = "Str0ngPass!" }, "127.0.0.1");

            tokens.AccessToken.ShouldBe("access-token");
            tokens.RefreshToken.ShouldNotBeNullOrWhiteSpace();
            tokens.RefreshTokenExpiresAt.ShouldBe(Now.AddDays(7));
        }

        [Fact]
        public async Task LoginAsync_NormalizesTheEmail_SoCasingAndPaddingDoNotMatter()
        {
            GivenUser("ayse@example.com", "Str0ngPass!");

            await Should.NotThrowAsync(() => _sut.LoginAsync(
                new LoginDto { Email = "  AYSE@Example.COM ", Password = "Str0ngPass!" }, null));
        }

        [Fact]
        public async Task LoginAsync_Throws_ForAWrongPassword()
        {
            GivenUser("ayse@example.com", "Str0ngPass!");

            await Should.ThrowAsync<AuthenticationFailedException>(() => _sut.LoginAsync(
                new LoginDto { Email = "ayse@example.com", Password = "wrong" }, null));
        }

        [Fact]
        public async Task LoginAsync_Throws_ForAnUnknownEmail()
        {
            _userDal.GetWithRoleByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns((User?)null);

            await Should.ThrowAsync<AuthenticationFailedException>(() => _sut.LoginAsync(
                new LoginDto { Email = "nobody@example.com", Password = "whatever" }, null));
        }

        [Fact]
        public async Task LoginAsync_Throws_ForADeactivatedAccount()
        {
            GivenUser("ayse@example.com", "Str0ngPass!", isActive: false);

            await Should.ThrowAsync<AuthenticationFailedException>(() => _sut.LoginAsync(
                new LoginDto { Email = "ayse@example.com", Password = "Str0ngPass!" }, null));
        }

        [Fact]
        public async Task LoginAsync_PutsTheUsersRoleAndTokenVersionIntoTheAccessToken()
        {
            GivenUser("admin@example.com", "Str0ngPass!", role: Role.Admin, tokenVersion: 4);

            await _sut.LoginAsync(new LoginDto { Email = "admin@example.com", Password = "Str0ngPass!" }, null);

            _tokenHelper.Received(1).CreateAccessToken(
                Arg.Is<TokenSubject>(s => s != null && s.Role == Role.Admin && s.TokenVersion == 4));
        }

        // ---------- register ----------

        [Fact]
        public async Task RegisterAsync_StoresAHashedPassword_NeverThePlaintext()
        {
            _userDal.AnyAsync(Arg.Any<Expression<Func<User, bool>>>(), Arg.Any<CancellationToken>())
                .Returns(false);
            _userDal.GetWithRoleByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
                .Returns(new User { Id = 1, Email = "new@example.com", Role = new Role { Name = Role.User } });

            User? captured = null;
            await _userDal.AddAsync(Arg.Do<User>(u => captured = u), Arg.Any<CancellationToken>());

            await _sut.RegisterAsync(NewRegistration(), "10.0.0.1");

            captured.ShouldNotBeNull();
            captured.PasswordHash.Length.ShouldBe(32);
            captured.PasswordSalt.Length.ShouldBe(16);
            _hasher.Verify("Str0ngPass!", captured.PasswordHash, captured.PasswordSalt).ShouldBeTrue();
        }

        [Fact]
        public async Task RegisterAsync_AssignsTheStandardUserRoleAndFirstTokenVersion()
        {
            _userDal.AnyAsync(Arg.Any<Expression<Func<User, bool>>>(), Arg.Any<CancellationToken>())
                .Returns(false);
            _userDal.GetWithRoleByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
                .Returns(new User { Id = 1, Email = "new@example.com", Role = new Role { Name = Role.User } });

            User? captured = null;
            await _userDal.AddAsync(Arg.Do<User>(u => captured = u), Arg.Any<CancellationToken>());

            await _sut.RegisterAsync(NewRegistration(), null);

            captured.ShouldNotBeNull();
            captured.RoleId.ShouldBe(2);
            captured.TokenVersion.ShouldBe(1);
            captured.Email.ShouldBe("new@example.com");
        }

        [Fact]
        public async Task RegisterAsync_Throws_WhenTheEmailIsAlreadyRegistered()
        {
            _userDal.AnyAsync(Arg.Any<Expression<Func<User, bool>>>(), Arg.Any<CancellationToken>())
                .Returns(true);

            ConflictException error = await Should.ThrowAsync<ConflictException>(
                () => _sut.RegisterAsync(NewRegistration(), null));

            error.MessageKey.ShouldBe("Error_EmailTaken");
        }

        // ---------- refresh rotation ----------

        [Fact]
        public async Task RefreshAsync_RotatesTheToken_AndMarksTheOldOneReplaced()
        {
            RefreshToken stored = GivenStoredToken("old-token");
            GivenUserById(1);
            _tokenHelper.CreateRefreshToken().Returns("new-token");

            AuthTokensDto tokens = await _sut.RefreshAsync("old-token", "10.0.0.1");

            tokens.RefreshToken.ShouldBe("new-token");
            stored.RevokedAt.ShouldBe(Now);
            stored.ReplacedByToken.ShouldBe("new-token");
        }

        [Fact]
        public async Task RefreshAsync_Throws_ForAnExpiredToken()
        {
            GivenStoredToken("old-token", expiresAt: Now.AddSeconds(-1));
            GivenUserById(1);

            await Should.ThrowAsync<AuthenticationFailedException>(
                () => _sut.RefreshAsync("old-token", null));
        }

        [Fact]
        public async Task RefreshAsync_Throws_ForAnUnknownToken()
        {
            _refreshTokenDal.GetAsync(Arg.Any<Expression<Func<RefreshToken, bool>>>(), Arg.Any<CancellationToken>())
                .Returns((RefreshToken?)null);

            await Should.ThrowAsync<AuthenticationFailedException>(
                () => _sut.RefreshAsync("ghost", null));
        }

        [Fact]
        public async Task RefreshAsync_RevokesEverySession_WhenAnAlreadyRotatedTokenIsReplayed()
        {
            GivenStoredToken("stolen-token", revokedAt: Now.AddMinutes(-5));
            var user = GivenUserById(1, tokenVersion: 3);

            await Should.ThrowAsync<AuthenticationFailedException>(
                () => _sut.RefreshAsync("stolen-token", null));

            // Reuse is treated as theft: refresh tokens are revoked in bulk and the
            // token version is bumped so live access tokens stop validating too.
            await _refreshTokenDal.Received(1).RevokeAllForUserAsync(1, Now, Arg.Any<CancellationToken>());
            user.TokenVersion.ShouldBe(4);
            await _userDal.Received(1).UpdateAsync(
                Arg.Is<User>(u => u != null && u.TokenVersion == 4), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task RefreshAsync_Throws_WhenTheAccountWasDeactivatedAfterSignIn()
        {
            GivenStoredToken("old-token");
            GivenUserById(1, isActive: false);

            await Should.ThrowAsync<AuthenticationFailedException>(
                () => _sut.RefreshAsync("old-token", null));
        }

        // ---------- logout / revocation ----------

        [Fact]
        public async Task LogoutAsync_RevokesTheToken()
        {
            RefreshToken stored = GivenStoredToken("live-token");

            await _sut.LogoutAsync("live-token");

            stored.RevokedAt.ShouldBe(Now);
            await _refreshTokenDal.Received(1).UpdateAsync(stored, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task LogoutAsync_IsANoOp_WhenNoTokenIsPresented()
        {
            await Should.NotThrowAsync(() => _sut.LogoutAsync(null));

            await _refreshTokenDal.DidNotReceive().UpdateAsync(
                Arg.Any<RefreshToken>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task RevokeAllAsync_BumpsTheTokenVersion()
        {
            var user = GivenUserById(9, tokenVersion: 1);

            await _sut.RevokeAllAsync(9);

            await _refreshTokenDal.Received(1).RevokeAllForUserAsync(9, Now, Arg.Any<CancellationToken>());
            user.TokenVersion.ShouldBe(2);
        }

        // ---------- token version check ----------

        [Theory]
        [InlineData(5, 5, true, true)]    // matching version, active user
        [InlineData(5, 4, true, false)]   // stale token after a revoke-all
        [InlineData(5, 5, false, false)]  // account deactivated
        public async Task IsTokenVersionCurrentAsync_ComparesAgainstTheStoredVersion(
            int storedVersion, int claimVersion, bool isActive, bool expected)
        {
            GivenUserById(3, tokenVersion: storedVersion, isActive: isActive);

            (await _sut.IsTokenVersionCurrentAsync(3, claimVersion)).ShouldBe(expected);
        }

        [Fact]
        public async Task IsTokenVersionCurrentAsync_ReturnsFalse_WhenTheUserIsGone()
        {
            _userDal.GetAsync(Arg.Any<Expression<Func<User, bool>>>(), Arg.Any<CancellationToken>())
                .Returns((User?)null);

            (await _sut.IsTokenVersionCurrentAsync(3, 1)).ShouldBeFalse();
        }

        // ---------- helpers ----------

        private static RegisterDto NewRegistration() => new()
        {
            FirstName = "Yeni",
            LastName = "Kullanıcı",
            Email = "New@Example.com",
            Password = "Str0ngPass!",
            ConfirmPassword = "Str0ngPass!",
            DepartmentId = 1
        };

        private void GivenUser(
            string email,
            string password,
            bool isActive = true,
            string role = Role.User,
            int tokenVersion = 1)
        {
            PasswordHashResult hashed = _hasher.Hash(password);

            _userDal.GetWithRoleByEmailAsync(email, Arg.Any<CancellationToken>()).Returns(new User
            {
                Id = 1,
                Email = email,
                FirstName = "Ayşe",
                LastName = "Yılmaz",
                IsActive = isActive,
                TokenVersion = tokenVersion,
                PasswordHash = hashed.Hash,
                PasswordSalt = hashed.Salt,
                Role = new Role { Name = role }
            });
        }

        private User GivenUserById(int id, bool isActive = true, int tokenVersion = 1)
        {
            var user = new User
            {
                Id = id,
                Email = "user@example.com",
                FirstName = "A",
                LastName = "B",
                IsActive = isActive,
                TokenVersion = tokenVersion,
                Role = new Role { Name = Role.User }
            };

            _userDal.GetWithRoleByIdAsync(id, Arg.Any<CancellationToken>()).Returns(user);
            _userDal.GetAsync(Arg.Any<Expression<Func<User, bool>>>(), Arg.Any<CancellationToken>()).Returns(user);

            return user;
        }

        private RefreshToken GivenStoredToken(
            string token,
            DateTime? expiresAt = null,
            DateTime? revokedAt = null)
        {
            var stored = new RefreshToken
            {
                Id = 1,
                UserId = 1,
                Token = token,
                CreatedAt = Now.AddDays(-1),
                ExpiresAt = expiresAt ?? Now.AddDays(6),
                RevokedAt = revokedAt
            };

            _refreshTokenDal.GetAsync(Arg.Any<Expression<Func<RefreshToken, bool>>>(), Arg.Any<CancellationToken>())
                .Returns(stored);

            return stored;
        }
    }
}
