namespace Core.Security.Jwt
{
    /// <summary>
    /// Identity carried inside an access token. Declared with primitives so this
    /// layer stays free of any dependency on the Entity project.
    /// </summary>
    public sealed record TokenSubject(
        int UserId,
        string Email,
        string FullName,
        string Role,
        int TokenVersion);

    public sealed record AccessToken(string Token, DateTime ExpiresAt);

    public interface ITokenHelper
    {
        AccessToken CreateAccessToken(TokenSubject subject);

        string CreateRefreshToken();
    }
}
