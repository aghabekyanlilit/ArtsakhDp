using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ArtsakhApp.Application._Common.Filters;
public class RequireBodyForFromBodyActionsFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        var hasFromBodyParameterNull = context.ActionDescriptor.Parameters
            .Where(p => p.BindingInfo?.BindingSource == BindingSource.Body)
            .Any(p =>
                !context.ActionArguments.ContainsKey(p.Name) ||
                context.ActionArguments[p.Name] == null);

        if (hasFromBodyParameterNull)
        {
            context.Result = new BadRequestObjectResult(new
            {
                errorCode = "EMPTY_BODY",
                message = "Request body cannot be null or empty."
            });
        }
    }

    public void OnActionExecuted(ActionExecutedContext context) { }
}
