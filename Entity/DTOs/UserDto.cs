using Core.Entities;

namespace Entity.DTOs
{
    public class UserDto : IDto
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? PhoneNumber { get; set; }
        public string? JobTitle { get; set; }
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = null!;
        public string RoleName { get; set; } = null!;

        public string FullName => $"{FirstName} {LastName}";
    }
}
