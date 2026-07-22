using Core.Entities;

namespace Entity.Concrete
{
    public class Office : IEntity, ISoftDeletable
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public bool IsActive { get; set; } = true;

        public ICollection<Table> Tables { get; set; } = [];
    }
}
