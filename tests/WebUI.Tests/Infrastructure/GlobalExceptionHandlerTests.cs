using Business.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using WebUI.Infrastructure;
using Xunit;

namespace WebUI.Tests.Infrastructure
{
    public class GlobalExceptionHandlerTests
    {
        private readonly GlobalExceptionHandler _sut = new(NullLogger<GlobalExceptionHandler>.Instance);

        [Fact]
        public async Task TryHandleAsync_ReturnsFalse_SoTheRequestReExecutesToTheErrorPage()
        {
            var context = new DefaultHttpContext();

            bool handled = await _sut.TryHandleAsync(context, new Exception("boom"), CancellationToken.None);

            handled.ShouldBeFalse();
        }

        [Fact]
        public async Task TryHandleAsync_SetsThe500Status_ForAnUnexpectedException()
        {
            var context = new DefaultHttpContext();

            await _sut.TryHandleAsync(context, new InvalidOperationException(), CancellationToken.None);

            context.Response.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        }

        [Fact]
        public async Task TryHandleAsync_MapsANotFoundExceptionToA404()
        {
            var context = new DefaultHttpContext();

            await _sut.TryHandleAsync(context, new NotFoundException("Table", 99), CancellationToken.None);

            context.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        }

        [Theory]
        [InlineData(typeof(NotFoundException), StatusCodes.Status404NotFound)]
        [InlineData(typeof(ConflictException), StatusCodes.Status409Conflict)]
        [InlineData(typeof(AuthenticationFailedException), StatusCodes.Status401Unauthorized)]
        [InlineData(typeof(BusinessException), StatusCodes.Status400BadRequest)]
        [InlineData(typeof(InvalidOperationException), StatusCodes.Status500InternalServerError)]
        public void StatusCodeFor_MapsEachExceptionTypeToItsHttpStatus(Type exceptionType, int expected)
        {
            Exception exception = exceptionType switch
            {
                var t when t == typeof(NotFoundException) => new NotFoundException("X", 1),
                var t when t == typeof(ConflictException) => new ConflictException("conflict"),
                var t when t == typeof(AuthenticationFailedException) => new AuthenticationFailedException(),
                var t when t == typeof(BusinessException) => new BusinessException("bad"),
                _ => new InvalidOperationException()
            };

            GlobalExceptionHandler.StatusCodeFor(exception).ShouldBe(expected);
        }

        [Fact]
        public void Describe_ResolvesTheLocalizedMessage_FromTheMessageKey()
        {
            System.Globalization.CultureInfo previous = System.Globalization.CultureInfo.CurrentUICulture;
            System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo("en-US");

            try
            {
                var exception = new ConflictException("fallback", "Error_ReservationOverlap");

                GlobalExceptionHandler.Describe(exception)
                    .ShouldBe("The table is already reserved for part of that period.");
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentUICulture = previous;
            }
        }
    }
}
