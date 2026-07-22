using Core.Entities;

namespace Entity.Concrete
{
    public class Status : IEntity
    {
        /// <summary>Seeded status ids — see StatusConfiguration.</summary>
        public const int Pending = 1;
        public const int Approved = 2;
        public const int Cancelled = 3;
        public const int Completed = 4;

        public int Id { get; set; }
        public string Name { get; set; } = null!;

        public ICollection<Reservation> Reservations { get; set; } = [];
    }
}
