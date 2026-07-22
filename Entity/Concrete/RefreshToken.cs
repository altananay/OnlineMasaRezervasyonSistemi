using Core.Entities;

namespace Entity.Concrete
{
    public class RefreshToken : IEntity
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Token { get; set; } = null!;
        public DateTime ExpiresAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? CreatedByIp { get; set; }
        public DateTime? RevokedAt { get; set; }

        /// <summary>Set when this token is rotated out, so reuse of the old one is detectable.</summary>
        public string? ReplacedByToken { get; set; }

        public User User { get; set; } = null!;

        public bool IsExpired(DateTime utcNow) => utcNow >= ExpiresAt;

        public bool IsUsable(DateTime utcNow) => RevokedAt is null && !IsExpired(utcNow);
    }
}
