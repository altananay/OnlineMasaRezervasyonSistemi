using Core.Entities;

namespace Entity.DTOs
{
    /// <summary>
    /// Write shape for the administrator user-edit form. Password material
    /// (`PasswordHash`, `PasswordSalt`), `TokenVersion` and `IsActive` are deliberately
    /// absent, so a crafted form cannot reach them through model binding.
    /// </summary>
    public class UserEditRequestDto : IDto
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? PhoneNumber { get; set; }
        public string? JobTitle { get; set; }
        public int DepartmentId { get; set; }
        public int RoleId { get; set; }
    }
}
