using Core.Security.Hashing;
using DataAccess.Concrete.EntityFramework;
using Entity.Concrete;
using Microsoft.EntityFrameworkCore;

namespace WebUI.Extensions
{
    public static class DatabaseSeedExtensions
    {
        /// <summary>
        /// Applies pending migrations and creates a starter data set in development.
        /// Roles and statuses come from migration seed data; this adds the sample office,
        /// department, tables and the first administrator.
        /// The admin password is read from configuration — never hardcoded — so no
        /// credential ends up in source control.
        /// </summary>
        public static async Task SeedDatabaseAsync(this IServiceProvider services)
        {
            await using AsyncServiceScope scope = services.CreateAsyncScope();

            ReservationDbContext context =
                scope.ServiceProvider.GetRequiredService<ReservationDbContext>();
            IConfiguration configuration =
                scope.ServiceProvider.GetRequiredService<IConfiguration>();
            ILogger logger = scope.ServiceProvider
                .GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseSeed");

            await context.Database.MigrateAsync();

            if (await context.Users.AnyAsync())
            {
                return;
            }

            string? adminPassword = configuration["Seed:AdminPassword"];

            if (string.IsNullOrWhiteSpace(adminPassword))
            {
                logger.LogWarning(
                    "Seed:AdminPassword is not configured, so no administrator was created. " +
                    "Run: dotnet user-secrets set \"Seed:AdminPassword\" \"<password>\" --project WebUI");
                return;
            }

            var department = new Department { Name = "Bilgi Teknolojileri" };
            var office = new Office { Name = "İstanbul Genel Müdürlük" };

            context.Departments.Add(department);
            context.Offices.Add(office);
            await context.SaveChangesAsync();

            context.Tables.AddRange(
                new Table { OfficeId = office.Id, Name = "Masa 1", Code = "IST-01", Capacity = 4 },
                new Table { OfficeId = office.Id, Name = "Masa 2", Code = "IST-02", Capacity = 6 },
                new Table { OfficeId = office.Id, Name = "Toplantı Masası", Code = "IST-03", Capacity = 12 });

            IPasswordHasher hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            PasswordHashResult hashed = hasher.Hash(adminPassword);

            string adminEmail = configuration["Seed:AdminEmail"] ?? "admin@example.com";

            context.Users.Add(new User
            {
                FirstName = "Sistem",
                LastName = "Yöneticisi",
                Email = adminEmail.ToLowerInvariant(),
                JobTitle = "Yönetici",
                DepartmentId = department.Id,
                RoleId = 1, // Admin — see RoleConfiguration seed data.
                IsActive = true,
                PasswordHash = hashed.Hash,
                PasswordSalt = hashed.Salt,
                TokenVersion = 1
            });

            await context.SaveChangesAsync();

            logger.LogInformation("Seeded starter data with administrator {Email}.", adminEmail);
        }
    }
}
