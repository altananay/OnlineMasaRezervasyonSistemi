using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Entity.Concrete;

namespace DataAccess.Concrete.EntityFramework.Configurations
{
    public class TableConfiguration : IEntityTypeConfiguration<Table>
    {
        public void Configure(EntityTypeBuilder<Table> builder)
        {
            builder.ToTable("Tables");
            builder.HasKey(t => t.Id);
            builder.Property(t => t.Name).IsRequired().HasMaxLength(150);
            builder.Property(t => t.Code).IsRequired().HasMaxLength(50);
            builder.HasIndex(t => t.Code).IsUnique();

            builder.HasOne(t => t.Office)
                .WithMany(o => o.Tables)
                .HasForeignKey(t => t.OfficeId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
