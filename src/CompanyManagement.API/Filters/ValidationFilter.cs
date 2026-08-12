using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CompanyManagement.API.Filters;

/// <summary>
/// Data annotation və FluentValidation nəticələrini bir 400 cavabında birləşdirir.
/// Annotation-lar sxemi (Swagger) təsvir edir, FluentValidation isə bazaya
/// müraciət edən qaydaları - unikal ad, unikal email - yoxlayır.
/// </summary>
public sealed class ValidationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(
        ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var errors = new Dictionary<string, string[]>();

        // Data annotation-lar model binding zamanı artıq işləyib.
        foreach (var entry in context.ModelState)
        {
            if (entry.Value.Errors.Count == 0) continue;

            errors[entry.Key] = entry.Value.Errors
                .Select(e => e.ErrorMessage)
                .ToArray();
        }

        // FluentValidation asinxron çağırılır - MustAsync qaydaları bazaya müraciət edir.
        var services = context.HttpContext.RequestServices;

        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null) continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (services.GetService(validatorType) is not IValidator validator) continue;

            var result = await validator.ValidateAsync(
                new ValidationContext<object>(argument),
                context.HttpContext.RequestAborted);

            // Nullable sahələr üçün qayda "Month.Value" adı ilə gəlir - sahə adına gətirilir.
            var grouped = result.Errors.GroupBy(
                e => e.PropertyName.EndsWith(".Value", StringComparison.Ordinal)
                    ? e.PropertyName[..^".Value".Length]
                    : e.PropertyName);

            foreach (var group in grouped)
            {
                // Sahənin annotation xətası varsa, təkrar mesaj verilmir.
                if (errors.ContainsKey(group.Key)) continue;

                errors[group.Key] = group.Select(e => e.ErrorMessage).Distinct().ToArray();
            }
        }

        if (errors.Count > 0)
        {
            context.Result = new BadRequestObjectResult(
                new ValidationProblemDetails(errors)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Instance = context.HttpContext.Request.Path
                });

            return;
        }

        await next();
    }
}
