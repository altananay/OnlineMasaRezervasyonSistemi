using Core.Entities;

namespace Entity.DTOs
{
    /// <summary>
    /// Shape consumed directly by FullCalendar's event source.
    /// Property names are lowercased by the JSON serializer to match its contract.
    /// </summary>
    public class CalendarEventDto : IDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!;
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public string OfficeName { get; set; } = null!;
        public string TableName { get; set; } = null!;
        public string OwnerFullName { get; set; } = null!;
        public string StatusName { get; set; } = null!;
        public int StatusId { get; set; }
        public string? Description { get; set; }
        public bool IsOwn { get; set; }
    }
}
