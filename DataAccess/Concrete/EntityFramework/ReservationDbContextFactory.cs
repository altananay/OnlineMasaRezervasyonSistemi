using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DataAccess.Concrete.EntityFramework
{
    /// <summary>
    /// Used only by the `dotnet ef` tooling. It lets migrations be created and applied
    /// from this project without booting the web host, so design-time work does not
    /// depend on WebUI's configuration being present.
    /// The connection string comes from ConnectionStrings__SqlServer when set; the
    /// fallback points at the local docker-compose instance and is never a secret,
    /// because the password still has to be supplied through the environment.
    /// </summary>
    public class ReservationDbContextFactory : IDesignTimeDbContextFactory<ReservationDbContext>
    {
        public ReservationDbContext CreateDbContext(string[] args)
        {
            string connectionString =
                Environment.GetEnvironmentVariable("ConnectionStrings__SqlServer")
                ?? "Server=localhost,1433;Database=MasaRezervasyon;User Id=sa;"
                   + "Password=;TrustServerCertificate=True;Encrypt=True";

            DbContextOptions<ReservationDbContext> options =
                new DbContextOptionsBuilder<ReservationDbContext>()
                    .UseSqlServer(connectionString)
                    .Options;

            return new ReservationDbContext(options);
        }
    }
}
