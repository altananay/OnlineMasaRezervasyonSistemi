using Core.Entities;

namespace Entity.DTOs
{
    public class TableDto : IDto
    {
        public int Id { get; set; }
        public int OfficeId { get; set; }
        public string OfficeName { get; set; } = null!;
        public string Name { get; set; } = null!;
        public string Code { get; set; } = null!;
        public int Capacity { get; set; }
        public bool IsActive { get; set; }
    }
}
