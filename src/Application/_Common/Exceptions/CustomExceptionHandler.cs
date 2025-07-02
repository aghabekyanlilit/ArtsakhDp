using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using ValidationException = ArtsakhApp.Application._Common.Exceptions.ValidationException;

namespace ArtsakhApp.Application._Common.Exceptions;

public class CustomExceptionHandler : IExceptionHandler
{
    private readonly Dictionary<Type, Func<HttpContext, Exception, Task>?> _exceptionHandlers;

    public CustomExceptionHandler()
    {
        // Register known exception types and handlers.
        _exceptionHandlers = new()
        {
            { typeof(ValidationException), HandleValidationException },
            { typeof(RestApiResponseException), HandleRestApiResponseException },
            { typeof(NotFoundException), HandleNotFoundException },
            { typeof(UnauthorizedAccessException), HandleUnauthorizedAccessException },
            { typeof(ForbiddenAccessException), HandleForbiddenAccessException },
        };
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        var exceptionType = exception.GetType();

        if (_exceptionHandlers.TryGetValue(exceptionType, out Func<HttpContext, Exception, Task>? handler))
        {
            if (handler is not null)
                await handler.Invoke(httpContext, exception);
            return true;
        }

        await HandleServerErrorException(httpContext, exception);
        return true;
    }

    private async Task HandleValidationException(HttpContext httpContext, Exception ex)
    {
        var exception = (ValidationException)ex;

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        await httpContext.Response.WriteAsJsonAsync(
            new ErrorResponse(StatusCodes.Status400BadRequest, errors: exception.Errors?.ToDictionary() )
        );
    }

    private async Task HandleServerErrorException(HttpContext httpContext, Exception ex)
    {
        Console.WriteLine(ex.Message);
        await httpContext.Response.WriteAsJsonAsync(
            new ErrorResponse(StatusCodes.Status500InternalServerError, message: ex.Message)
        );
    }


    private async Task HandleNotFoundException(HttpContext httpContext, Exception ex)
    {
        var exception = (NotFoundException)ex;

        httpContext.Response.StatusCode = StatusCodes.Status404NotFound;

        await httpContext.Response.WriteAsJsonAsync(
            new ErrorResponse(StatusCodes.Status404NotFound, message: exception.Message)
        );
    }

    private async Task HandleUnauthorizedAccessException(HttpContext httpContext, Exception ex)
    {
        httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;

        await httpContext.Response.WriteAsJsonAsync(
            new ErrorResponse(StatusCodes.Status401Unauthorized)
        );
    }

    private async Task HandleForbiddenAccessException(HttpContext httpContext, Exception ex)
    {
        httpContext.Response.StatusCode = StatusCodes.Status403Forbidden;

        await httpContext.Response.WriteAsJsonAsync(
            new ErrorResponse(StatusCodes.Status403Forbidden)
        );
    }

    private async Task HandleRestApiResponseException(HttpContext httpContext, Exception ex)
    {
        var exception = (RestApiResponseException)ex;

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        await httpContext.Response.WriteAsJsonAsync(
            new ErrorResponse(StatusCodes.Status400BadRequest, message: exception.Message)
        );
    }
}
