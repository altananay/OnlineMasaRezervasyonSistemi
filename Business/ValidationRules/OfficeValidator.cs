using Business.Resources;
using Entity.DTOs;
using FluentValidation;

namespace Business.ValidationRules
{
    public class OfficeValidator : AbstractValidator<OfficeRequestDto>
    {
        public OfficeValidator()
        {
            RuleFor(o => o.Name)
                .NotEmpty().WithMessage(_ => Messages.Get("Office_Name_Required"))
                .MaximumLength(150);
        }
    }
}
