namespace Business.Exceptions
{
    /// <summary>
    /// Base for errors that represent a rejected business operation rather than a
    /// defect. The web layer maps these to a user-facing message, not a 500 page.
    /// </summary>
    public class BusinessException : Exception
    {
        public BusinessException(string message) : base(message)
        {
        }

        /// <summary>
        /// Resource key used to localize the message. Falls back to <see cref="Exception.Message"/>.
        /// </summary>
        public string? MessageKey { get; init; }

        public object[] MessageArguments { get; init; } = [];
    }
}
