using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Core.Security.Jwt
{
    public sealed class JwtTokenHelper : ITokenHelper
    {
        /// <summary>Non-standard claim carrying <c>User.TokenVersion</c>.</summary>
        public const string TokenVersionClaim = "token_version";

        private const int RefreshTokenBytes = 64;

        private readonly JwtOptions _options;
        private readonly TimeProvider _timeProvider;

        public JwtTokenHelper(IOptions<JwtOptions> options, TimeProvider timeProvider)
        {
            _options = options.Value;
            _timeProvider = timeProvider;
        }

        public AccessToken CreateAccessToken(TokenSubject subject)
        {
            DateTime issuedAt = _timeProvider.GetUtcNow().UtcDateTime;
            DateTime expiresAt = issuedAt.AddMinutes(_options.AccessTokenMinutes);

            var credentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)),
                SecurityAlgorithms.HmacSha256);

            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = _options.Issuer,
                Audience = _options.Audience,
                IssuedAt = issuedAt,
                NotBefore = issuedAt,
                Expires = expiresAt,
                SigningCredentials = credentials,
                Claims = new Dictionary<string, object>
                {
                    [ClaimTypes.NameIdentifier] = subject.UserId.ToString(),
                    [ClaimTypes.Email] = subject.Email,
                    [ClaimTypes.Name] = subject.FullName,
                    [ClaimTypes.Role] = subject.Role,
                    [TokenVersionClaim] = subject.TokenVersion
                }
            };

            string token = new JsonWebTokenHandler().CreateToken(descriptor);

            return new AccessToken(token, expiresAt);
        }

        public string CreateRefreshToken()
        {
            return Convert.ToBase64String(RandomNumberGenerator.GetBytes(RefreshTokenBytes));
        }
    }
}
