using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Nutria.Application.Commons.Exceptions;

namespace Nutria.Api.Middlewares;

public class GlobalErrorHandler(IProblemDetailsService problemDetails, ILogger<GlobalErrorHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, detail) = Describe(exception);

        if (status >= StatusCodes.Status500InternalServerError)
            logger.LogError(
                exception, "Request {Method} {Path} failed.", context.Request.Method, context.Request.Path);

        context.Response.StatusCode = status;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails { Status = status, Detail = detail }
        });
    }

    private static (int Status, string? Detail) Describe(Exception exception) => exception switch
    {
        EntityException => (StatusCodes.Status422UnprocessableEntity, exception.Message),
        HandlerException => (StatusCodes.Status400BadRequest, exception.Message),
        NotFoundException => (StatusCodes.Status404NotFound, exception.Message),
        ConflictException => (StatusCodes.Status409Conflict, exception.Message),
        UnavailableException => (StatusCodes.Status503ServiceUnavailable, exception.Message),
        BadHttpRequestException badRequest => (badRequest.StatusCode, "The request is malformed or incomplete."),
        _ => (StatusCodes.Status500InternalServerError, null)
    };
}
