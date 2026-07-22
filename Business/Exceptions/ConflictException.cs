namespace Business.Exceptions
{
    /// <summary>Raised when an operation clashes with existing data (overlapping reservation, duplicate email).</summary>
    public sealed class ConflictException : BusinessException
    {
        public ConflictException(string message, string? messageKey = null, params object[] messageArguments)
            : base(message)
        {
            MessageKey = messageKey;
            MessageArguments = messageArguments;
        }
    }
}
