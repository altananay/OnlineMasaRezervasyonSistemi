using DataAccess.Concrete.EntityFramework;
using Entity.Concrete;
using Entity.DTOs;
using Shouldly;
using Xunit;

namespace DataAccess.Tests
{
    public class EfReservationDalTests : SqliteTestFixture
    {
        private static readonly DateTime Day = new(2026, 7, 23, 0, 0, 0, DateTimeKind.Utc);

        private readonly EfReservationDal _sut;
        private readonly int _tableId;
        private readonly int _userId;

        public EfReservationDalTests()
        {
            _sut = new EfReservationDal(Context);

            Office office = SeedOffice();
            Department department = SeedDepartment();
            _tableId = SeedTable(office.Id).Id;
            _userId = SeedUser(department.Id).Id;

            // Existing booking: 10:00 - 12:00
            SeedReservation(_userId, _tableId, At(10), At(12));
        }

        // ---------- overlap ----------

        [Theory]
        [InlineData(10, 12, true, "identical window")]
        [InlineData(9, 13, true, "fully contains the existing booking")]
        [InlineData(10.5, 11.5, true, "fully inside the existing booking")]
        [InlineData(9, 11, true, "overlaps the start")]
        [InlineData(11, 13, true, "overlaps the end")]
        [InlineData(8, 10, false, "ends exactly when the existing one starts")]
        [InlineData(12, 14, false, "starts exactly when the existing one ends")]
        [InlineData(6, 8, false, "entirely before")]
        [InlineData(14, 16, false, "entirely after")]
        public async Task HasOverlapAsync_TreatsIntervalsAsHalfOpen(
            double startHour, double endHour, bool expected, string because)
        {
            bool actual = await _sut.HasOverlapAsync(_tableId, At(startHour), At(endHour));

            actual.ShouldBe(expected, because);
        }

        [Fact]
        public async Task HasOverlapAsync_IgnoresOtherTables()
        {
            int otherTable = SeedTable(Context.Offices.First().Id, code: "M-02").Id;

            (await _sut.HasOverlapAsync(otherTable, At(10), At(12))).ShouldBeFalse();
        }

        [Fact]
        public async Task HasOverlapAsync_IgnoresCancelledReservations()
        {
            SeedReservation(_userId, _tableId, At(14), At(16), Status.Cancelled);

            (await _sut.HasOverlapAsync(_tableId, At(14), At(16))).ShouldBeFalse();
        }

        [Fact]
        public async Task HasOverlapAsync_ExcludesTheReservationBeingEdited()
        {
            Reservation existing = Context.Reservations.First();

            (await _sut.HasOverlapAsync(_tableId, At(10), At(12), existing.Id)).ShouldBeFalse();
            (await _sut.HasOverlapAsync(_tableId, At(10), At(12))).ShouldBeTrue();
        }

        // ---------- calendar projection ----------

        [Fact]
        public async Task GetCalendarEventsAsync_ReturnsOnlyBookingsIntersectingTheRange()
        {
            SeedReservation(_userId, _tableId, At(30), At(31)); // next day

            List<CalendarEventDto> events = await _sut.GetCalendarEventsAsync(
                At(0), At(24), _userId, officeId: null, onlyMine: false);

            events.Count.ShouldBe(1);
            events[0].Start.ShouldBe(At(10));
            events[0].End.ShouldBe(At(12));
        }

        [Fact]
        public async Task GetCalendarEventsAsync_JoinsTableOfficeUserAndStatusNames()
        {
            List<CalendarEventDto> events = await _sut.GetCalendarEventsAsync(
                At(0), At(24), _userId, null, false);

            CalendarEventDto item = events.ShouldHaveSingleItem();
            item.TableName.ShouldBe("Masa M-01");
            item.OfficeName.ShouldBe("Istanbul");
            item.OwnerFullName.ShouldBe("Ayşe Yılmaz");
            item.StatusName.ShouldBe("Pending");
            item.IsOwn.ShouldBeTrue();
        }

        [Fact]
        public async Task GetCalendarEventsAsync_ExcludesCancelledBookings()
        {
            Reservation existing = Context.Reservations.First();
            existing.StatusId = Status.Cancelled;
            await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

            List<CalendarEventDto> events = await _sut.GetCalendarEventsAsync(
                At(0), At(24), _userId, null, false);

            events.ShouldBeEmpty();
        }

        [Fact]
        public async Task GetCalendarEventsAsync_FiltersByOffice()
        {
            Office otherOffice = SeedOffice("Ankara");
            int otherTable = SeedTable(otherOffice.Id, code: "A-01").Id;
            SeedReservation(_userId, otherTable, At(13), At(14));

            List<CalendarEventDto> istanbul = await _sut.GetCalendarEventsAsync(
                At(0), At(24), _userId, officeId: Context.Offices.First().Id, onlyMine: false);

            istanbul.ShouldHaveSingleItem().OfficeName.ShouldBe("Istanbul");
        }

        [Fact]
        public async Task GetCalendarEventsAsync_OnlyMine_IncludesBookingsWhereTheUserIsAParticipant()
        {
            User other = SeedUser(Context.Departments.First().Id, "mehmet@example.com");
            Reservation theirs = SeedReservation(other.Id, _tableId, At(14), At(15));

            Context.ReservationParticipants.Add(new ReservationParticipant
            {
                ReservationId = theirs.Id,
                UserId = _userId,
                IsActive = true
            });
            await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

            List<CalendarEventDto> mine = await _sut.GetCalendarEventsAsync(
                At(0), At(24), _userId, null, onlyMine: true);

            mine.Count.ShouldBe(2);
            mine.ShouldContain(e => !e.IsOwn && e.OwnerFullName == "Ayşe Yılmaz");
        }

        [Fact]
        public async Task GetCalendarEventsAsync_OnlyMine_ExcludesUnrelatedBookings()
        {
            User other = SeedUser(Context.Departments.First().Id, "mehmet@example.com");
            SeedReservation(other.Id, _tableId, At(14), At(15));

            List<CalendarEventDto> mine = await _sut.GetCalendarEventsAsync(
                At(0), At(24), _userId, null, onlyMine: true);

            mine.ShouldHaveSingleItem().IsOwn.ShouldBeTrue();
        }

        // ---------- user reservation list ----------

        [Fact]
        public async Task GetReservationDtosByUserAsync_CountsActiveParticipantsOnly()
        {
            Reservation existing = Context.Reservations.First();
            User guest = SeedUser(Context.Departments.First().Id, "guest@example.com");

            Context.ReservationParticipants.AddRange(
                new ReservationParticipant { ReservationId = existing.Id, UserId = guest.Id, IsActive = true });
            await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

            List<ReservationDto> rows = await _sut.GetReservationDtosByUserAsync(_userId);

            rows.ShouldHaveSingleItem().ParticipantCount.ShouldBe(1);
        }

        [Fact]
        public async Task GetReservationDtosByUserAsync_ReturnsNewestFirst()
        {
            SeedReservation(_userId, _tableId, At(20), At(21));

            List<ReservationDto> rows = await _sut.GetReservationDtosByUserAsync(_userId);

            rows.Select(r => r.StartsAt).ShouldBe([At(20), At(10)]);
        }

        [Fact]
        public async Task GetReservationDtosByUserAsync_ExcludesOtherUsers()
        {
            User other = SeedUser(Context.Departments.First().Id, "mehmet@example.com");
            SeedReservation(other.Id, _tableId, At(14), At(15));

            (await _sut.GetReservationDtosByUserAsync(other.Id)).ShouldHaveSingleItem();
        }

        // ---------- elapsed completion ----------

        [Fact]
        public async Task CompleteElapsedAsync_MovesPastPendingBookingsToCompleted()
        {
            int affected = await _sut.CompleteElapsedAsync(_userId, At(13));

            affected.ShouldBe(1);
            Context.ChangeTracker.Clear();
            Context.Reservations.Single().StatusId.ShouldBe(Status.Completed);
        }

        [Fact]
        public async Task CompleteElapsedAsync_LeavesBookingsThatHaveNotEndedYet()
        {
            (await _sut.CompleteElapsedAsync(_userId, At(11))).ShouldBe(0);
        }

        [Fact]
        public async Task CompleteElapsedAsync_LeavesCancelledBookingsAlone()
        {
            Reservation existing = Context.Reservations.First();
            existing.StatusId = Status.Cancelled;
            await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
            Context.ChangeTracker.Clear();

            (await _sut.CompleteElapsedAsync(_userId, At(13))).ShouldBe(0);
        }

        private static DateTime At(double hours) => Day.AddHours(hours);
    }
}
