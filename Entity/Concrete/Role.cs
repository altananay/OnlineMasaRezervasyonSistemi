using Core.Entities;

namespace Entity.Concrete
{
    public class Role : IEntity
    {
        public const string Admin = "Admin";
        public const string User = "User";

        public int Id { get; set; }
        public string Name { get; set; } = null!;

        public ICollection<Entity.Concrete.User> Users { get; set; } = [];
    }
}
