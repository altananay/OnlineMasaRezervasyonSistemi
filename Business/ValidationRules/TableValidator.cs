using Business.Resources;
using Entity.DTOs;
using FluentValidation;

namespace Business.ValidationRules
{
    public class TableValidator : AbstractValidator<TableRequestDto>
    {
        public TableValidator()
        {
            RuleFor(t => t.Name)
                .NotEmpty().WithMessage(_ => Messages.Get("Table_Name_Required"))
                .MaximumLength(150);

            RuleFor(t => t.Code)
                .NotEmpty().WithMessage(_ => Messages.Get("Table_Code_Required"))
                .MaximumLength(50);

            RuleFor(t => t.OfficeId)
                .GreaterThan(0).WithMessage(_ => Messages.Get("Table_Office_Required"));

            RuleFor(t => t.Capacity)
                .InclusiveBetween(1, 100).WithMessage(_ => Messages.Get("Table_Capacity_Range"));
        }
    }
}
