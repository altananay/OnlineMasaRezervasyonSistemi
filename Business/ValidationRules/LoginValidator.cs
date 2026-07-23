using Business.Resources;
using Entity.DTOs;
using FluentValidation;

namespace Business.ValidationRules
{
    public class LoginValidator : AbstractValidator<LoginDto>
    {
        public LoginValidator()
        {
            RuleFor(l => l.Email)
                .NotEmpty().WithMessage(_ => Messages.Get("User_Email_Required"))
                .EmailAddress().WithMessage(_ => Messages.Get("User_Email_Invalid"));

            RuleFor(l => l.Password)
                .NotEmpty().WithMessage(_ => Messages.Get("Password_Required"));
        }
    }
}
