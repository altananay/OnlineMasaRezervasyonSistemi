using DataAccess.Concrete.EntityFramework;
using Entity.Concrete;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Tests
{
    /// <summary>
    /// Backs each test with a private in-memory SQLite database. SQLite is used rather
    /// than the InMemory provider so the LINQ under test is actually translated to SQL.
    /// </summary>
    public abstract class SqliteTestFixture : IDisposable
    {
        private readonly SqliteConnection _connection;

        protected SqliteTestFixture()
        {
            _connection = new SqliteConnection("Filename=:memory:");
            _connection.Open();

            DbContextOptions<ReservationDbContext> options =
                new DbContextOptionsBuilder<ReservationDbContext>()
                    .UseSqlite(_connection)
                    .Options;

            Context = new ReservationDbContext(options);
            Context.Database.EnsureCreated();
        }

        protected ReservationDbContext Context { get; }

        public void Dispose()
        {
            Context.Dispose();
            _connection.Dispose();
            GC.SuppressFinalize(this);
        }

        protected Office SeedOffice(string name = "Istanbul", bool isActive = true)
        {
            var office = new Office { Name = name, IsActive = isActive };
            Context.Offices.Add(office);
            Context.SaveChanges();

            return office;
        }

        protected Department SeedDepartment(string name = "Yazılım")
        {
            var department = new Department { Name = name };
            Context.Departments.Add(department);
            Context.SaveChanges();

            return department;
        }

        protected Table SeedTable(int officeId, string code = "M-01", int capacity = 4, bool isActive = true)
        {
            var table = new Table
            {
                OfficeId = officeId,
                Name = $"Masa {code}",
                Code = code,
                Capacity = capacity,
                IsActive = isActive
            };

            Context.Tables.Add(table);
            Context.SaveChanges();

            return table;
        }

        protected User SeedUser(
            int departmentId,
            string email = "ayse@example.com",
            bool isActive = true,
            int roleId = Role.UserId)
        {
            var user = new User
            {
                FirstName = "Ayşe",
                LastName = "Yılmaz",
                Email = email,
                JobTitle = "Mühendis",
                DepartmentId = departmentId,
                RoleId = roleId,
                IsActive = isActive,
                PasswordHash = new byte[32],
                PasswordSalt = new byte[16],
                TokenVersion = 1
            };

            Context.Users.Add(user);
            Context.SaveChanges();

            return user;
        }

        protected Reservation SeedReservation(
            int userId,
            int tableId,
            DateTime startsAt,
            DateTime endsAt,
            int statusId = Status.Pending)
        {
            var reservation = new Reservation
            {
                UserId = userId,
                TableId = tableId,
                StartsAt = startsAt,
                EndsAt = endsAt,
                StatusId = statusId,
                CreatedAt = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            Context.Reservations.Add(reservation);
            Context.SaveChanges();

            return reservation;
        }
    }
}
