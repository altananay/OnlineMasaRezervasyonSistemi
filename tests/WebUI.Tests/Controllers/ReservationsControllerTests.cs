using System.Security.Claims;
using Business.Abstract;
using Business.Exceptions;
using Business.ValidationRules;
using Entity.Concrete;
using Entity.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using NSubstitute;
using Shouldly;
using WebUI.Controllers;
using Xunit;

namespace WebUI.Tests.Controllers
{
    public class ReservationsControllerTests
    {
        private static readonly DateTime Now = new(2026, 7, 23, 9, 0, 0, DateTimeKind.Utc);

        private readonly IReservationService _reservations = Substitute.For<IReservationService>();
        private readonly ITableService _tables = Substitute.For<ITableService>();
        private readonly IAuthorizationService _authorization = Substitute.For<IAuthorizationService>();
        private readonly IValidator<ReservationRequestDto> _validator =
            new ReservationRequestValidator(new FixedTime(Now));
        private readonly ReservationsController _sut;

        public ReservationsControllerTests()
        {
            _sut = new ReservationsController(_reservations, _tables, _authorization, _validator);
            _sut.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = Principal(userId: 7) }
            };
            _sut.TempData = new TempDataDictionary(
                _sut.ControllerContext.HttpContext, Substitute.For<ITempDataProvider>());
        }

        [Fact]
        public async Task Create_RedirectsToTheCalendar_OnSuccess()
        {
            _reservations.CreateAsync(Arg.Any<ReservationRequestDto>(), 7, Arg.Any<CancellationToken>())
                .Returns(new Reservation { Id = 1 });

            IActionResult result = await _sut.Create(ValidRequest(), CancellationToken.None);

            RedirectToActionResult redirect = result.ShouldBeOfType<RedirectToActionResult>();
            redirect.ControllerName.ShouldBe("Calendar");
            redirect.ActionName.ShouldBe("Index");
        }

        [Fact]
        public async Task Create_TakesTheOwnerFromThePrincipal_NotTheRequest()
        {
            _reservations.CreateAsync(Arg.Any<ReservationRequestDto>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
                .Returns(new Reservation { Id = 1 });

            await _sut.Create(ValidRequest(), CancellationToken.None);

            await _reservations.Received(1).CreateAsync(
                Arg.Any<ReservationRequestDto>(), 7, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Create_RedisplaysTheForm_WhenValidationFails()
        {
            ReservationRequestDto invalid = ValidRequest();
            invalid.TableId = 0;

            IActionResult result = await _sut.Create(invalid, CancellationToken.None);

            result.ShouldBeOfType<ViewResult>();
            _sut.ModelState.IsValid.ShouldBeFalse();
            await _reservations.DidNotReceive().CreateAsync(
                Arg.Any<ReservationRequestDto>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Create_ShowsTheRuleMessage_WhenTheBookingConflicts()
        {
            _reservations.CreateAsync(Arg.Any<ReservationRequestDto>(), 7, Arg.Any<CancellationToken>())
                .Returns<Reservation>(_ => throw new ConflictException(
                    "overlap", "Error_ReservationOverlap"));

            IActionResult result = await _sut.Create(ValidRequest(), CancellationToken.None);

            result.ShouldBeOfType<ViewResult>();
            _sut.ModelState[string.Empty]!.Errors
                .ShouldContain(e => e.ErrorMessage.Contains("rezerve", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public async Task Cancel_IsForbidden_WhenThePolicyRejectsTheCaller()
        {
            _reservations.GetByIdAsync(5, Arg.Any<CancellationToken>())
                .Returns(new Reservation { Id = 5, UserId = 99 });
            _authorization.AuthorizeAsync(Arg.Any<ClaimsPrincipal>(), Arg.Any<object>(), Arg.Any<string>())
                .Returns(AuthorizationResult.Failed());

            IActionResult result = await _sut.Cancel(5, CancellationToken.None);

            result.ShouldBeOfType<ForbidResult>();
            await _reservations.DidNotReceive().ChangeStatusAsync(
                Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Cancel_SetsTheCancelledStatus_WhenAllowed()
        {
            _reservations.GetByIdAsync(5, Arg.Any<CancellationToken>())
                .Returns(new Reservation { Id = 5, UserId = 7 });
            _authorization.AuthorizeAsync(Arg.Any<ClaimsPrincipal>(), Arg.Any<object>(), Arg.Any<string>())
                .Returns(AuthorizationResult.Success());

            await _sut.Cancel(5, CancellationToken.None);

            await _reservations.Received(1).ChangeStatusAsync(
                5, Status.Cancelled, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Index_ShowsOnlyTheSignedInUsersReservations()
        {
            _reservations.GetByUserAsync(7, Arg.Any<CancellationToken>()).Returns([]);

            await _sut.Index(CancellationToken.None);

            await _reservations.Received(1).GetByUserAsync(7, Arg.Any<CancellationToken>());
        }

        private static ReservationRequestDto ValidRequest() => new()
        {
            TableId = 1,
            StartsAt = Now.AddHours(1),
            EndsAt = Now.AddHours(2)
        };

        private static ClaimsPrincipal Principal(int userId)
        {
            return new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                    new Claim(ClaimTypes.Role, Role.User)
                ],
                "Test", ClaimTypes.Name, ClaimTypes.Role));
        }

        private sealed class FixedTime(DateTime utcNow) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow() =>
                new(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc));

            public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
        }
    }
}
