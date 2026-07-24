using Core.Entities;

namespace Entity.DTOs
{
    /// <summary>
    /// Write shape for the office admin form. `IsActive` is deliberately absent so it
    /// can never be set through model binding — activation is owned by soft delete.
    /// </summary>
    public class OfficeRequestDto : IDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
    }
}
