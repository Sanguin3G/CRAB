using Crab.Api.Integrations.Crm;
using Microsoft.AspNetCore.Diagnostics;

namespace Crab.Api.Middleware;

internal sealed class CrmExceptionHandler(ILogger<CrmExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            CrmApiDisabledException => (
                StatusCodes.Status503ServiceUnavailable,
                "CRM integration disabled",
                "CRM customer lookup is disabled in the current environment."),
            CrmApiTimeoutException => (
                StatusCodes.Status504GatewayTimeout,
                "CRM request timed out",
                "The CRM service did not respond in time."),
            CrmApiBadResponseException badResponse when badResponse.StatusCode == StatusCodes.Status400BadRequest => (
                StatusCodes.Status400BadRequest,
                "CRM request rejected",
                "The CRM service rejected the request."),
            CrmApiUnavailableException => (
                StatusCodes.Status502BadGateway,
                "CRM service unavailable",
                "The CRM service could not be reached."),
            CrmApiBadResponseException => (
                StatusCodes.Status502BadGateway,
                "Unexpected CRM response",
                "The CRM service returned an unexpected response."),
            _ => (0, string.Empty, string.Empty)
        };

        if (statusCode == 0)
        {
            return false;
        }

        logger.LogWarning(
            exception,
            "CRM integration failure mapped to HTTP {StatusCode} for {Path}",
            statusCode,
            httpContext.Request.Path);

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
