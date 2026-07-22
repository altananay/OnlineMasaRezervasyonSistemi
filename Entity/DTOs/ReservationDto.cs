using Core.Entities;

namespace Entity.DTOs
{
    public class ReservationDto : IDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string UserFullName { get; set; } = null!;
        public int TableId { get; set; }
        public string TableName { get; set; } = null!;
        public string OfficeName { get; set; } = null!;
        public DateTime StartsAt { get; set; }
        public DateTime EndsAt { get; set; }
        public int StatusId { get; set; }
        public string StatusName { get; set; } = null!;
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; }
        public int ParticipantCount { get; set; }
    }
}
