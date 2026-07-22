namespace Business.Exceptions
{
    /// <summary>
    /// Raised for any failed sign-in or token exchange. Deliberately carries a single
    /// generic message so the response cannot be used to enumerate valid accounts.
    /// </summary>
    public sealed class AuthenticationFailedException : BusinessException
    {
        public AuthenticationFailedException()
            : base("Invalid credentials.")
        {
            MessageKey = "Error_InvalidCredentials";
        }
    }
}
