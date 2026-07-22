using Core.Entities;

namespace Entity.Concrete
{
    public class ReservationParticipant : IEntity, ISoftDeletable
    {
        public int Id { get; set; }
        public int ReservationId { get; set; }
        public int UserId { get; set; }
        public bool IsActive { get; set; } = true;

        public Reservation Reservation { get; set; } = null!;
        public User User { get; set; } = null!;
    }
}
