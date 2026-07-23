using Core.Entities;

namespace Entity.Concrete
{
    public class Table : IEntity, ISoftDeletable
    {
        public int Id { get; set; }
        public int OfficeId { get; set; }
        public string Name { get; set; } = null!;
        public string Code { get; set; } = null!;

        /// <summary>Maximum number of people the table seats, participants included.</summary>
        public int Capacity { get; set; }

        public bool IsActive { get; set; } = true;

        public Office Office { get; set; } = null!;
        public ICollection<Reservation> Reservations { get; set; } = [];
    }
}
