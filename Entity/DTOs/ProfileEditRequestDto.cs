using Core.Entities;

namespace Entity.DTOs
{
    /// <summary>
    /// Write shape for a user editing their own profile. `Email`, `RoleId`, `IsActive`
    /// and password material are not present, so a user cannot change their address,
    /// escalate their role or reactivate themselves through this form.
    /// </summary>
    public class ProfileEditRequestDto : IDto
    {
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string? PhoneNumber { get; set; }
        public string? JobTitle { get; set; }
        public int DepartmentId { get; set; }
    }
}
