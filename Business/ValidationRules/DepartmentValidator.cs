using Business.Resources;
using Entity.DTOs;
using FluentValidation;

namespace Business.ValidationRules
{
    public class DepartmentValidator : AbstractValidator<DepartmentRequestDto>
    {
        public DepartmentValidator()
        {
            RuleFor(d => d.Name)
                .NotEmpty().WithMessage(_ => Messages.Get("Department_Name_Required"))
                .MaximumLength(150);
        }
    }
}
