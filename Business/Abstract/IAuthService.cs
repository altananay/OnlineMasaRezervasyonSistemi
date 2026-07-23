using Entity.DTOs;

namespace Business.Abstract
{
    public interface IAuthService
    {
        Task<AuthTokensDto> RegisterAsync(
            RegisterDto request,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        Task<AuthTokensDto> LoginAsync(
            LoginDto request,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Rotates the refresh token. Presenting an already-rotated token is treated
        /// as theft: every token of that user is revoked and its token version bumped.
        /// </summary>
        Task<AuthTokensDto> RefreshAsync(
            string refreshToken,
            string? ipAddress,
            CancellationToken cancellationToken = default);

        Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken = default);

        Task RevokeAllAsync(int userId, CancellationToken cancellationToken = default);

        /// <summary>Compares the token's version claim against the stored one.</summary>
        Task<bool> IsTokenVersionCurrentAsync(
            int userId,
            int tokenVersion,
            CancellationToken cancellationToken = default);
    }
}
