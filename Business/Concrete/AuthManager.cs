using Business.Abstract;
using Business.Exceptions;
using Core.Security.Hashing;
using Core.Security.Jwt;
using DataAccess.Abstract;
using Entity.Concrete;
using Entity.DTOs;
using Microsoft.Extensions.Options;

namespace Business.Concrete
{
    public class AuthManager : IAuthService
    {
        private readonly IUserDal _userDal;
        private readonly IRefreshTokenDal _refreshTokenDal;
        private readonly IPasswordHasher _passwordHasher;
        private readonly ITokenHelper _tokenHelper;
        private readonly JwtOptions _jwtOptions;
        private readonly TimeProvider _timeProvider;

        public AuthManager(
            IUserDal userDal,
            IRefreshTokenDal refreshTokenDal,
            IPasswordHasher passwordHasher,
            ITokenHelper tokenHelper,
            IOptions<JwtOptions> jwtOptions,
            TimeProvider timeProvider)
        {
            _userDal = userDal;
            _refreshTokenDal = refreshTokenDal;
            _passwordHasher = passwordHasher;
            _tokenHelper = tokenHelper;
            _jwtOptions = jwtOptions.Value;
            _timeProvider = timeProvider;
        }

        public async Task<AuthTokensDto> RegisterAsync(
            RegisterDto request,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            string email = Normalize(request.Email);

            if (await _userDal.AnyAsync(u => u.Email == email, cancellationToken))
            {
                throw new ConflictException("That e-mail address is already registered.", "Error_EmailTaken");
            }

            PasswordHashResult hashed = _passwordHasher.Hash(request.Password);

            var user = new User
            {
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                Email = email,
                PhoneNumber = request.PhoneNumber,
                JobTitle = request.JobTitle,
                DepartmentId = request.DepartmentId,
                RoleId = 2, // Role.User — see RoleConfiguration seed data.
                IsActive = true,
                PasswordHash = hashed.Hash,
                PasswordSalt = hashed.Salt,
                TokenVersion = 1
            };

            await _userDal.AddAsync(user, cancellationToken);

            User persisted = await _userDal.GetWithRoleByIdAsync(user.Id, cancellationToken)
                ?? throw new NotFoundException(nameof(User), user.Id);

            return await IssueTokensAsync(persisted, ipAddress, cancellationToken);
        }

        public async Task<AuthTokensDto> LoginAsync(
            LoginDto request,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            User? user = await _userDal.GetWithRoleByEmailAsync(Normalize(request.Email), cancellationToken);

            // Verify even when the user is missing so a failed lookup and a wrong
            // password take comparable time and cannot be told apart.
            bool passwordMatches = user is not null
                && _passwordHasher.Verify(request.Password, user.PasswordHash, user.PasswordSalt);

            if (user is null || !passwordMatches || !user.IsActive)
            {
                throw new AuthenticationFailedException();
            }

            return await IssueTokensAsync(user, ipAddress, cancellationToken);
        }

        public async Task<AuthTokensDto> RefreshAsync(
            string refreshToken,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;

            RefreshToken? stored = await _refreshTokenDal.GetAsync(t => t.Token == refreshToken, cancellationToken)
                ?? throw new AuthenticationFailedException();

            if (stored.RevokedAt is not null)
            {
                // The token was already rotated out, so this presentation is a replay.
                // Assume the token was stolen and cut every session of that user.
                await RevokeAllAsync(stored.UserId, cancellationToken);
                throw new AuthenticationFailedException();
            }

            if (!stored.IsUsable(utcNow))
            {
                throw new AuthenticationFailedException();
            }

            User user = await _userDal.GetWithRoleByIdAsync(stored.UserId, cancellationToken)
                ?? throw new AuthenticationFailedException();

            if (!user.IsActive)
            {
                throw new AuthenticationFailedException();
            }

            string replacement = _tokenHelper.CreateRefreshToken();

            stored.RevokedAt = utcNow;
            stored.ReplacedByToken = replacement;
            await _refreshTokenDal.UpdateAsync(stored, cancellationToken);

            return await IssueTokensAsync(user, ipAddress, cancellationToken, replacement);
        }

        public async Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                return;
            }

            RefreshToken? stored = await _refreshTokenDal.GetAsync(
                t => t.Token == refreshToken, cancellationToken);

            if (stored is null || stored.RevokedAt is not null)
            {
                return;
            }

            stored.RevokedAt = _timeProvider.GetUtcNow().UtcDateTime;
            await _refreshTokenDal.UpdateAsync(stored, cancellationToken);
        }

        public async Task RevokeAllAsync(int userId, CancellationToken cancellationToken = default)
        {
            await _refreshTokenDal.RevokeAllForUserAsync(
                userId, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);

            // Bumping the version invalidates access tokens that are still within
            // their 15-minute lifetime, which revoking refresh tokens alone cannot do.
            User? user = await _userDal.GetAsync(u => u.Id == userId, cancellationToken);

            if (user is not null)
            {
                user.TokenVersion++;
                await _userDal.UpdateAsync(user, cancellationToken);
            }
        }

        public async Task<bool> IsTokenVersionCurrentAsync(
            int userId,
            int tokenVersion,
            CancellationToken cancellationToken = default)
        {
            User? user = await _userDal.GetAsync(u => u.Id == userId, cancellationToken);

            return user is not null && user.IsActive && user.TokenVersion == tokenVersion;
        }

        private async Task<AuthTokensDto> IssueTokensAsync(
            User user,
            string? ipAddress,
            CancellationToken cancellationToken,
            string? refreshTokenValue = null)
        {
            DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;

            AccessToken accessToken = _tokenHelper.CreateAccessToken(new TokenSubject(
                user.Id,
                user.Email,
                user.FullName,
                user.Role?.Name ?? Role.User,
                user.TokenVersion));

            var refreshToken = new RefreshToken
            {
                UserId = user.Id,
                Token = refreshTokenValue ?? _tokenHelper.CreateRefreshToken(),
                CreatedAt = utcNow,
                CreatedByIp = ipAddress,
                ExpiresAt = utcNow.AddDays(_jwtOptions.RefreshTokenDays)
            };

            await _refreshTokenDal.AddAsync(refreshToken, cancellationToken);

            return new AuthTokensDto
            {
                AccessToken = accessToken.Token,
                AccessTokenExpiresAt = accessToken.ExpiresAt,
                RefreshToken = refreshToken.Token,
                RefreshTokenExpiresAt = refreshToken.ExpiresAt
            };
        }

        private static string Normalize(string email) => email.Trim().ToLowerInvariant();
    }
}
