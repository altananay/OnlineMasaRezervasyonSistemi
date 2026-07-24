using Core.Entities;

namespace Entity.Concrete
{
    public class Role : IEntity
    {
        public const string Admin = "Admin";
        public const string User = "User";

        /// <summary>Seeded role ids — see RoleConfiguration.HasData.</summary>
        public const int AdminId = 1;
        public const int UserId = 2;

        public int Id { get; set; }
        public string Name { get; set; } = null!;

        public ICollection<Entity.Concrete.User> Users { get; set; } = [];
    }
}
