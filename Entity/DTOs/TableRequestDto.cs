using Core.Entities;

namespace Entity.DTOs
{
    /// <summary>Write shape for the table admin form. `IsActive` is intentionally not bindable.</summary>
    public class TableRequestDto : IDto
    {
        public int Id { get; set; }
        public int OfficeId { get; set; }
        public string Name { get; set; } = null!;
        public string Code { get; set; } = null!;
        public int Capacity { get; set; }
    }
}
