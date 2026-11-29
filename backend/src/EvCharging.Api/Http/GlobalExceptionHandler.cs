using EvCharging.Core.Energy;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EvCharging.Api.Http;

internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        (int status, string code, string detail) = exception switch
        {
            GenerationDataUnavailableException => (
                StatusCodes.Status503ServiceUnavailable,
                "ENERGY_DATA_UNAVAILABLE",
                "Energy data provider is temporarily unavailable. Please try again in a few minutes."),
            BadHttpRequestException bad => (
                bad.StatusCode,
                "BAD_REQUEST",
                "The request is malformed. Check the parameters and the JSON body."),
            _ => (
                StatusCodes.Status500InternalServerError,
                "INTERNAL_ERROR",
                "An unexpected error occurred."),
        };

        if (status >= 500)
        {
            logger.LogError(exception, "Request {Method} {Path} failed", context.Request.Method, context.Request.Path);
        }

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Detail = detail,
                Extensions = { ["code"] = code },
            },
        });
    }
}
