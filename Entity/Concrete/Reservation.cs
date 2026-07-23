using Core.Entities;

namespace Entity.Concrete
{
    public class Reservation : IEntity
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int TableId { get; set; }

        /// <summary>
        /// Date and time are stored together (not as a separate date + TimeSpan pair)
        /// so overlap checks are a single comparison and the calendar endpoint can
        /// hand FullCalendar an ISO timestamp directly.
        /// </summary>
        public DateTime StartsAt { get; set; }

        public DateTime EndsAt { get; set; }

        public int StatusId { get; set; }
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; }

        public User User { get; set; } = null!;
        public Table Table { get; set; } = null!;
        public Status Status { get; set; } = null!;
        public ICollection<ReservationParticipant> Participants { get; set; } = [];
    }
}
