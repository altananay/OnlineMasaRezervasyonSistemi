using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Entity.Concrete;

namespace DataAccess.Concrete.EntityFramework.Configurations
{
    public class StatusConfiguration : IEntityTypeConfiguration<Status>
    {
        public void Configure(EntityTypeBuilder<Status> builder)
        {
            builder.ToTable("Statuses");
            builder.HasKey(s => s.Id);
            builder.Property(s => s.Name).IsRequired().HasMaxLength(50);
            builder.HasIndex(s => s.Name).IsUnique();

            // Stored culture-neutral; the UI resolves the display text through the
            // localizer so a single row renders correctly in both tr-TR and en-US.
            builder.HasData(
                new Status { Id = Status.Pending, Name = "Pending" },
                new Status { Id = Status.Approved, Name = "Approved" },
                new Status { Id = Status.Cancelled, Name = "Cancelled" },
                new Status { Id = Status.Completed, Name = "Completed" });
        }
    }
}
