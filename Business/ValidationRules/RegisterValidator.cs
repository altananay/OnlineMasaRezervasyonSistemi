using Business.Configuration;
using Business.Resources;
using Entity.DTOs;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace Business.ValidationRules
{
    public class RegisterValidator : AbstractValidator<RegisterDto>
    {
        public RegisterValidator(IOptions<RegistrationOptions> options)
        {
            RegistrationOptions settings = options.Value;

            RuleFor(r => r.FirstName)
                .NotEmpty().WithMessage(_ => Messages.Get("User_FirstName_Required"))
                .MaximumLength(100);

            RuleFor(r => r.LastName)
                .NotEmpty().WithMessage(_ => Messages.Get("User_LastName_Required"))
                .MaximumLength(100);

            RuleFor(r => r.Email)
                .NotEmpty().WithMessage(_ => Messages.Get("User_Email_Required"))
                .EmailAddress().WithMessage(_ => Messages.Get("User_Email_Invalid"))
                .MaximumLength(256);

            if (settings.AllowedEmailDomains.Length > 0)
            {
                string joined = string.Join(", ", settings.AllowedEmailDomains);

                RuleFor(r => r.Email)
                    .Must(email => HasAllowedDomain(email, settings.AllowedEmailDomains))
                    .WithMessage(_ => Messages.Format("User_Email_Domain", joined));
            }

            RuleFor(r => r.DepartmentId)
                .GreaterThan(0).WithMessage(_ => Messages.Get("User_Department_Required"));

            RuleFor(r => r.Password)
                .NotEmpty().WithMessage(_ => Messages.Get("Password_Required"))
                .MinimumLength(settings.MinimumPasswordLength)
                .WithMessage(_ => Messages.Format("Password_TooShort", settings.MinimumPasswordLength));

            RuleFor(r => r.ConfirmPassword)
                .Equal(r => r.Password).WithMessage(_ => Messages.Get("Password_Mismatch"));
        }

        private static bool HasAllowedDomain(string? email, string[] allowedDomains)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return false;
            }

            int at = email.LastIndexOf('@');

            if (at < 0 || at == email.Length - 1)
            {
                return false;
            }

            string domain = email[(at + 1)..];

            return allowedDomains.Any(d => string.Equals(d, domain, StringComparison.OrdinalIgnoreCase));
        }
    }
}
