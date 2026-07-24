using Business.Exceptions;
using Business.Resources;
using Microsoft.AspNetCore.Diagnostics;

namespace WebUI.Infrastructure
{
    /// <summary>
    /// Last-resort handler for anything a controller did not deal with. Business
    /// exceptions are expected outcomes and are logged at warning level without a stack
    /// trace; everything else is a defect and is logged as an error. The response status
    /// code is mapped from the exception type, then the request is re-executed against
    /// /Home/Error by the exception-handler middleware to render the themed page.
    /// </summary>
    public sealed class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            if (exception is BusinessException business)
            {
                _logger.LogWarning("Business rule rejected the request: {Message}", business.Message);
            }
            else
            {
                _logger.LogError(exception, "Unhandled exception while processing {Path}.", httpContext.Request.Path);
            }

            httpContext.Response.StatusCode = StatusCodeFor(exception);

            // Returning false hands the request to UseExceptionHandler("/Home/Error"),
            // which renders the themed error page while preserving the status set above.
            return ValueTask.FromResult(false);
        }

        /// <summary>Maps an exception to the HTTP status code the client should see.</summary>
        public static int StatusCodeFor(Exception exception) => exception switch
        {
            NotFoundException => StatusCodes.Status404NotFound,
            AuthenticationFailedException => StatusCodes.Status401Unauthorized,
            ConflictException => StatusCodes.Status409Conflict,
            BusinessException => StatusCodes.Status400BadRequest,
            _ => StatusCodes.Status500InternalServerError
        };

        /// <summary>Resolves the user-facing text for a business exception.</summary>
        public static string Describe(BusinessException exception)
        {
            return exception.MessageKey is null
                ? exception.Message
                : Messages.Format(exception.MessageKey, exception.MessageArguments);
        }
    }
}
