using Core.Entities;

namespace Entity.DTOs
{
    /// <summary>
    /// Write-side shape for creating/updating a reservation. The owning user id is
    /// never bound from the request — it comes from the authenticated principal.
    /// </summary>
    public class ReservationRequestDto : IDto
    {
        public int Id { get; set; }
        public int TableId { get; set; }
        public DateTime StartsAt { get; set; }
        public DateTime EndsAt { get; set; }
        public string? Description { get; set; }
        public List<int> ParticipantUserIds { get; set; } = [];
    }
}
