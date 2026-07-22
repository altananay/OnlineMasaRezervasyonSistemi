using Business.Resources;
using Entity.DTOs;
using FluentValidation;

namespace Business.ValidationRules
{
    public class ReservationRequestValidator : AbstractValidator<ReservationRequestDto>
    {
        /// <summary>Upper bound on a single booking, in hours.</summary>
        public const int MaximumHours = 12;

        public ReservationRequestValidator(TimeProvider timeProvider)
        {
            RuleFor(r => r.TableId)
                .GreaterThan(0).WithMessage(_ => Messages.Get("Reservation_Table_Required"));

            RuleFor(r => r.StartsAt)
                .NotEmpty().WithMessage(_ => Messages.Get("Reservation_Start_Required"))
                .Must(start => start >= timeProvider.GetLocalNow().DateTime)
                .WithMessage(_ => Messages.Get("Reservation_Start_Not_Past"));

            RuleFor(r => r.EndsAt)
                .NotEmpty().WithMessage(_ => Messages.Get("Reservation_End_Required"))
                .GreaterThan(r => r.StartsAt)
                .WithMessage(_ => Messages.Get("Reservation_End_After_Start"));

            RuleFor(r => r)
                .Must(r => (r.EndsAt - r.StartsAt).TotalHours <= MaximumHours)
                .WithName(nameof(ReservationRequestDto.EndsAt))
                .WithMessage(_ => Messages.Format("Reservation_Too_Long", MaximumHours));
        }
    }
}
