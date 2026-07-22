using Business.Exceptions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using WebUI.Infrastructure;

namespace WebUI.Controllers
{
    /// <summary>
    /// Shared plumbing for MVC controllers: running a FluentValidation validator into
    /// <see cref="Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary"/> and
    /// surfacing business-rule failures. Both were copy-pasted into every action before.
    /// </summary>
    public abstract class AppController : Controller
    {
        /// <summary>
        /// Validates the model and returns true when it passes; otherwise fills
        /// ModelState so the view re-renders with messages next to the fields.
        /// </summary>
        protected async Task<bool> ValidateAsync<T>(
            IValidator<T> validator,
            T model,
            CancellationToken cancellationToken = default)
        {
            ValidationResult result = await validator.ValidateAsync(model, cancellationToken);

            if (result.IsValid)
            {
                return true;
            }

            foreach (ValidationFailure failure in result.Errors)
            {
                ModelState.AddModelError(failure.PropertyName, failure.ErrorMessage);
            }

            return false;
        }

        /// <summary>Adds a localized, form-level message for a rejected business rule.</summary>
        protected void AddBusinessError(BusinessException exception)
        {
            ModelState.AddModelError(string.Empty, GlobalExceptionHandler.Describe(exception));
        }

        /// <summary>Queues a one-shot banner shown after a redirect.</summary>
        protected void Notify(string message, string level = "success")
        {
            TempData["NotificationMessage"] = message;
            TempData["NotificationLevel"] = level;
        }
    }
}
