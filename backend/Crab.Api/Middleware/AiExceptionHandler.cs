using Crab.Api.AI;
using Microsoft.AspNetCore.Diagnostics;

namespace Crab.Api.Middleware;

public sealed class AiExceptionHandler(
    ILogger<AiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            AiRequestException => (StatusCodes.Status400BadRequest, "Invalid assistant request", exception.Message),
            AiConfigurationException => (StatusCodes.Status503ServiceUnavailable, "Assistant unavailable", "The assistant is not configured for this environment."),
            AiProviderException => (StatusCodes.Status502BadGateway, "Assistant provider unavailable", "The assistant provider could not complete the request."),
            _ => (0, string.Empty, string.Empty)
        };

        if (statusCode == 0)
        {
            return false;
        }

        logger.LogWarning(
            exception,
            "Assistant request failed with status code {StatusCode}",
            statusCode);

        httpContext.Response.StatusCode = statusCode;

        await Results.Problem(
            statusCode: statusCode,
            title: title,
            detail: detail,
            instance: httpContext.Request.Path)
            .ExecuteAsync(httpContext);

        return true;
    }
}
