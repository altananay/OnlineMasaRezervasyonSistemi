using Business.Resources;
using Entity.DTOs;
using FluentValidation;

namespace Business.ValidationRules
{
    /// <summary>Rules for a user editing their own profile. No email, role or password fields.</summary>
    public class ProfileValidator : AbstractValidator<ProfileEditRequestDto>
    {
        public ProfileValidator()
        {
            RuleFor(p => p.FirstName)
                .NotEmpty().WithMessage(_ => Messages.Get("User_FirstName_Required"))
                .MaximumLength(100);

            RuleFor(p => p.LastName)
                .NotEmpty().WithMessage(_ => Messages.Get("User_LastName_Required"))
                .MaximumLength(100);

            RuleFor(p => p.JobTitle)
                .NotEmpty().WithMessage(_ => Messages.Get("User_JobTitle_Required"));

            RuleFor(p => p.DepartmentId)
                .GreaterThan(0).WithMessage(_ => Messages.Get("User_Department_Required"));
        }
    }
}
