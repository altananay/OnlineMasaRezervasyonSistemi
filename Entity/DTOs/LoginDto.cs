using Core.Entities;

namespace Entity.DTOs
{
    public class LoginDto : IDto
    {
        public string Email { get; set; } = null!;
        public string Password { get; set; } = null!;
    }
}
