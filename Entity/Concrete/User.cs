using Core.Entities;

namespace Entity.Concrete
{
    public class User : IEntity, ISoftDeletable
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? PhoneNumber { get; set; }
        public string? JobTitle { get; set; }
        public int DepartmentId { get; set; }
        public int RoleId { get; set; }
        public bool IsActive { get; set; } = true;

        public byte[] PasswordHash { get; set; } = [];
        public byte[] PasswordSalt { get; set; } = [];

        /// <summary>
        /// Bumped on password change, role change or "sign out everywhere".
        /// Written into every access token as a claim and compared on each request,
        /// so already-issued tokens stop validating immediately.
        /// </summary>
        public int TokenVersion { get; set; }

        public Department Department { get; set; } = null!;
        public Role Role { get; set; } = null!;
        public ICollection<Reservation> Reservations { get; set; } = [];
        public ICollection<ReservationParticipant> Participations { get; set; } = [];
        public ICollection<RefreshToken> RefreshTokens { get; set; } = [];

        public string FullName => $"{FirstName} {LastName}";
    }
}
