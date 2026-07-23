using Business.Resources;
using Entity.Concrete;
using FluentValidation;

namespace Business.ValidationRules
{
    public class DepartmentValidator : AbstractValidator<Department>
    {
        public DepartmentValidator()
        {
            RuleFor(d => d.Name)
                .NotEmpty().WithMessage(_ => Messages.Get("Department_Name_Required"))
                .MaximumLength(150);
        }
    }
}
