namespace Core.Security.Jwt
{
    public class JwtOptions
    {
        public const string SectionName = "Jwt";

        public string Issuer { get; set; } = null!;
        public string Audience { get; set; } = null!;

        /// <summary>
        /// Base64 or plain secret, at least 32 bytes. Supplied through User Secrets in
        /// development and an environment variable in production — never appsettings.json.
        /// </summary>
        public string SigningKey { get; set; } = null!;

        public int AccessTokenMinutes { get; set; } = 15;
        public int RefreshTokenDays { get; set; } = 7;
    }
}
