using ArtsakhApp.Application._Common.Attributes;
using ArtsakhApp.Application._Common.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ArtsakhApp.Application._Common.Filters;
public class FluentValidationFilter(IServiceProvider serviceProvider) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var skipValidation = context.ActionDescriptor.EndpointMetadata
           .OfType<SkipValidationAttribute>()
           .Any();

        if (skipValidation)
        {
            await next();
            return;
        }

        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument == null) continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            var validator = serviceProvider.GetService(validatorType) as IValidator;

            if (validator == null) continue;

            var validationContext = new ValidationContext<object>(argument);
            var validationResult = await validator.ValidateAsync(validationContext);

            if (!validationResult.IsValid)
            {
                var formattedErrors = ValidationErrorFormatter.Format(validationResult);

                context.Result = new BadRequestObjectResult(formattedErrors);

                return;
            }
        }

        await next();
    }
}

