using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Entity.Concrete;

namespace DataAccess.Concrete.EntityFramework.Configurations
{
    public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
    {
        public void Configure(EntityTypeBuilder<RefreshToken> builder)
        {
            builder.ToTable("RefreshTokens");
            builder.HasKey(t => t.Id);
            builder.Property(t => t.Token).IsRequired().HasMaxLength(88);
            builder.Property(t => t.ReplacedByToken).HasMaxLength(88);
            builder.Property(t => t.CreatedByIp).HasMaxLength(45);
            builder.HasIndex(t => t.Token).IsUnique();

            builder.HasOne(t => t.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
