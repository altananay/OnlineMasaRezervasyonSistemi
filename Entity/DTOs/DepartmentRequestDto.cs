using Core.Entities;

namespace Entity.DTOs
{
    /// <summary>Write shape for the department admin form. `IsActive` is intentionally not bindable.</summary>
    public class DepartmentRequestDto : IDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
    }
}
