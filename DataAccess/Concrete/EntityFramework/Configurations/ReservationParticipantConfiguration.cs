using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Entity.Concrete;

namespace DataAccess.Concrete.EntityFramework.Configurations
{
    public class ReservationParticipantConfiguration : IEntityTypeConfiguration<ReservationParticipant>
    {
        public void Configure(EntityTypeBuilder<ReservationParticipant> builder)
        {
            builder.ToTable("ReservationParticipants");
            builder.HasKey(p => p.Id);
            builder.HasIndex(p => new { p.ReservationId, p.UserId }).IsUnique();

            builder.HasOne(p => p.Reservation)
                .WithMany(r => r.Participants)
                .HasForeignKey(p => p.ReservationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(p => p.User)
                .WithMany(u => u.Participations)
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
