using Business.Concrete;
using Business.Exceptions;
using Business.Tests.TestSupport;
using DataAccess.Abstract;
using Entity.Concrete;
using Entity.DTOs;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Business.Tests.Concrete
{
    public class ReservationManagerTests
    {
        private static readonly DateTime Now = new(2026, 7, 23, 9, 0, 0, DateTimeKind.Utc);

        private readonly IReservationDal _reservationDal = Substitute.For<IReservationDal>();
        private readonly IReservationParticipantDal _participantDal = Substitute.For<IReservationParticipantDal>();
        private readonly ITableDal _tableDal = Substitute.For<ITableDal>();
        private readonly FixedTimeProvider _time = new(Now);
        private readonly ReservationManager _sut;

        public ReservationManagerTests()
        {
            _sut = new ReservationManager(_reservationDal, _participantDal, _tableDal, _time);
        }

        // ---------- happy path ----------

        [Fact]
        public async Task CreateAsync_PersistsTheReservation_WhenEveryRuleIsSatisfied()
        {
            GivenTable(capacity: 4);
            GivenNoOverlap();

            Reservation created = await _sut.CreateAsync(Request(), ownerUserId: 7);

            created.UserId.ShouldBe(7);
            created.TableId.ShouldBe(1);
            created.StatusId.ShouldBe(Status.Pending);
            created.CreatedAt.ShouldBe(Now);
            await _reservationDal.Received(1).AddAsync(Arg.Any<Reservation>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task CreateAsync_StoresParticipants_ExcludingTheOwnerAndDuplicates()
        {
            GivenTable(capacity: 5);
            GivenNoOverlap();

            ReservationRequestDto request = Request();
            request.ParticipantUserIds = [7, 8, 8, 9];

            await _sut.CreateAsync(request, ownerUserId: 7);

            await _participantDal.Received(1).AddRangeAsync(
                Arg.Is<IEnumerable<ReservationParticipant>>(p =>
                    p != null && p.Select(x => x.UserId).OrderBy(x => x).SequenceEqual(new[] { 8, 9 })),
                Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task CreateAsync_SkipsTheParticipantWrite_WhenNobodyElseIsInvited()
        {
            GivenTable(capacity: 4);
            GivenNoOverlap();

            await _sut.CreateAsync(Request(), ownerUserId: 7);

            await _participantDal.DidNotReceive().AddRangeAsync(
                Arg.Any<IEnumerable<ReservationParticipant>>(), Arg.Any<CancellationToken>());
        }

        // ---------- overlap rule ----------

        [Fact]
        public async Task CreateAsync_Throws_WhenTheTableIsAlreadyBooked()
        {
            GivenTable(capacity: 4);
            _reservationDal.HasOverlapAsync(
                    Arg.Any<int>(), Arg.Any<DateTime>(), Arg.Any<DateTime>(),
                    Arg.Any<int?>(), Arg.Any<CancellationToken>())
                .Returns(true);

            ConflictException error = await Should.ThrowAsync<ConflictException>(
                () => _sut.CreateAsync(Request(), ownerUserId: 7));

            error.MessageKey.ShouldBe("Error_ReservationOverlap");
            await _reservationDal.DidNotReceive().AddAsync(Arg.Any<Reservation>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task CreateAsync_ChecksOverlapAgainstTheExactRequestedWindow()
        {
            GivenTable(capacity: 4);
            GivenNoOverlap();

            ReservationRequestDto request = Request();

            await _sut.CreateAsync(request, ownerUserId: 7);

            await _reservationDal.Received(1).HasOverlapAsync(
                request.TableId, request.StartsAt, request.EndsAt,
                null, Arg.Any<CancellationToken>());
        }

        // ---------- capacity rule ----------

        [Fact]
        public async Task CreateAsync_Throws_WhenSeatsNeededExceedCapacity()
        {
            GivenTable(capacity: 2);
            GivenNoOverlap();

            ReservationRequestDto request = Request();
            request.ParticipantUserIds = [8, 9]; // owner + 2 guests = 3 > 2

            ConflictException error = await Should.ThrowAsync<ConflictException>(
                () => _sut.CreateAsync(request, ownerUserId: 7));

            error.MessageKey.ShouldBe("Error_CapacityExceeded");
            error.MessageArguments.ShouldBe([2, 3]);
        }

        [Fact]
        public async Task CreateAsync_Succeeds_WhenSeatsNeededExactlyMatchCapacity()
        {
            GivenTable(capacity: 3);
            GivenNoOverlap();

            ReservationRequestDto request = Request();
            request.ParticipantUserIds = [8, 9]; // owner + 2 guests = 3 == 3

            await Should.NotThrowAsync(() => _sut.CreateAsync(request, ownerUserId: 7));
        }

        [Fact]
        public async Task CreateAsync_DoesNotCountTheOwnerTwice_WhenTheyAreAlsoListedAsParticipant()
        {
            GivenTable(capacity: 2);
            GivenNoOverlap();

            ReservationRequestDto request = Request();
            request.ParticipantUserIds = [7, 8]; // owner listed again + 1 guest = 2 seats

            await Should.NotThrowAsync(() => _sut.CreateAsync(request, ownerUserId: 7));
        }

        // ---------- time rules ----------

        [Fact]
        public async Task CreateAsync_Throws_WhenTheStartIsInThePast()
        {
            GivenTable(capacity: 4);
            GivenNoOverlap();

            ReservationRequestDto request = Request();
            request.StartsAt = Now.AddHours(-1);
            request.EndsAt = Now.AddHours(1);

            ConflictException error = await Should.ThrowAsync<ConflictException>(
                () => _sut.CreateAsync(request, ownerUserId: 7));

            error.MessageKey.ShouldBe("Error_StartInPast");
        }

        [Theory]
        [InlineData(0)]   // end == start
        [InlineData(-1)]  // end before start
        public async Task CreateAsync_Throws_WhenTheEndIsNotAfterTheStart(int endOffsetHours)
        {
            GivenTable(capacity: 4);
            GivenNoOverlap();

            ReservationRequestDto request = Request();
            request.EndsAt = request.StartsAt.AddHours(endOffsetHours);

            ConflictException error = await Should.ThrowAsync<ConflictException>(
                () => _sut.CreateAsync(request, ownerUserId: 7));

            error.MessageKey.ShouldBe("Error_EndBeforeStart");
        }

        // ---------- table rules ----------

        [Fact]
        public async Task CreateAsync_Throws_WhenTheTableDoesNotExist()
        {
            _tableDal.GetAsync(Arg.Any<System.Linq.Expressions.Expression<Func<Table, bool>>>(),
                    Arg.Any<CancellationToken>())
                .Returns((Table?)null);

            await Should.ThrowAsync<NotFoundException>(() => _sut.CreateAsync(Request(), ownerUserId: 7));
        }

        [Fact]
        public async Task CreateAsync_Throws_WhenTheTableIsDeactivated()
        {
            GivenTable(capacity: 4, isActive: false);
            GivenNoOverlap();

            ConflictException error = await Should.ThrowAsync<ConflictException>(
                () => _sut.CreateAsync(Request(), ownerUserId: 7));

            error.MessageKey.ShouldBe("Error_TableInactive");
        }

        // ---------- status transitions ----------

        [Fact]
        public async Task ChangeStatusAsync_WritesTheNewStatus()
        {
            var existing = new Reservation { Id = 5, StatusId = Status.Pending };
            _reservationDal.GetAsync(Arg.Any<System.Linq.Expressions.Expression<Func<Reservation, bool>>>(),
                    Arg.Any<CancellationToken>())
                .Returns(existing);

            await _sut.ChangeStatusAsync(5, Status.Approved);

            await _reservationDal.Received(1).UpdateAsync(
                Arg.Is<Reservation>(r => r != null && r.Id == 5 && r.StatusId == Status.Approved),
                Arg.Any<CancellationToken>());
        }

        [Theory]
        [InlineData(Status.Pending)]
        [InlineData(Status.Approved)]
        [InlineData(Status.Cancelled)]
        [InlineData(Status.Completed)]
        public async Task ChangeStatusAsync_Accepts_EverySeededStatus(int statusId)
        {
            _reservationDal.GetAsync(Arg.Any<System.Linq.Expressions.Expression<Func<Reservation, bool>>>(),
                    Arg.Any<CancellationToken>())
                .Returns(new Reservation { Id = 5, StatusId = Status.Pending });

            await Should.NotThrowAsync(() => _sut.ChangeStatusAsync(5, statusId));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(5)]
        [InlineData(999)]
        public async Task ChangeStatusAsync_Rejects_AnUnknownStatusId_BeforeTouchingTheDatabase(int statusId)
        {
            NotFoundException error = await Should.ThrowAsync<NotFoundException>(
                () => _sut.ChangeStatusAsync(5, statusId));

            error.EntityName.ShouldBe(nameof(Status));
            error.Id.ShouldBe(statusId);

            // The invalid id must be caught before any load or write reaches the DAL,
            // so it never becomes an opaque foreign-key violation.
            await _reservationDal.DidNotReceive().GetAsync(
                Arg.Any<System.Linq.Expressions.Expression<Func<Reservation, bool>>>(), Arg.Any<CancellationToken>());
            await _reservationDal.DidNotReceive().UpdateAsync(
                Arg.Any<Reservation>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetByIdAsync_Throws_WhenTheReservationIsMissing()
        {
            _reservationDal.GetAsync(Arg.Any<System.Linq.Expressions.Expression<Func<Reservation, bool>>>(),
                    Arg.Any<CancellationToken>())
                .Returns((Reservation?)null);

            await Should.ThrowAsync<NotFoundException>(() => _sut.GetByIdAsync(99));
        }

        [Fact]
        public async Task CompleteElapsedAsync_PassesTheCurrentTimeThrough()
        {
            _reservationDal.CompleteElapsedAsync(7, Now, Arg.Any<CancellationToken>()).Returns(2);

            (await _sut.CompleteElapsedAsync(7)).ShouldBe(2);
        }

        // ---------- helpers ----------

        private static ReservationRequestDto Request() => new()
        {
            TableId = 1,
            StartsAt = Now.AddHours(1),
            EndsAt = Now.AddHours(2)
        };

        private void GivenTable(int capacity, bool isActive = true)
        {
            _tableDal.GetAsync(Arg.Any<System.Linq.Expressions.Expression<Func<Table, bool>>>(),
                    Arg.Any<CancellationToken>())
                .Returns(new Table { Id = 1, Capacity = capacity, IsActive = isActive, Name = "M-1", Code = "M1" });
        }

        private void GivenNoOverlap()
        {
            _reservationDal.HasOverlapAsync(
                    Arg.Any<int>(), Arg.Any<DateTime>(), Arg.Any<DateTime>(),
                    Arg.Any<int?>(), Arg.Any<CancellationToken>())
                .Returns(false);
        }
    }
}
