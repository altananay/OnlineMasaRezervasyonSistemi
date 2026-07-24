using Business.Resources;
using Entity.DTOs;
using FluentValidation;

namespace Business.ValidationRules
{
    /// <summary>Rules for the administrator user-edit form (no password involved).</summary>
    public class UserValidator : AbstractValidator<UserEditRequestDto>
    {
        public UserValidator()
        {
            RuleFor(u => u.FirstName)
                .NotEmpty().WithMessage(_ => Messages.Get("User_FirstName_Required"))
                .MaximumLength(100);

            RuleFor(u => u.LastName)
                .NotEmpty().WithMessage(_ => Messages.Get("User_LastName_Required"))
                .MaximumLength(100);

            RuleFor(u => u.Email)
                .NotEmpty().WithMessage(_ => Messages.Get("User_Email_Required"))
                .EmailAddress().WithMessage(_ => Messages.Get("User_Email_Invalid"))
                .MaximumLength(256);

            RuleFor(u => u.JobTitle)
                .NotEmpty().WithMessage(_ => Messages.Get("User_JobTitle_Required"));

            RuleFor(u => u.DepartmentId)
                .GreaterThan(0).WithMessage(_ => Messages.Get("User_Department_Required"));

            RuleFor(u => u.RoleId)
                .Must(id => id == Entity.Concrete.Role.AdminId || id == Entity.Concrete.Role.UserId)
                .WithMessage(_ => Messages.Get("User_Role_Invalid"));
        }
    }
}
