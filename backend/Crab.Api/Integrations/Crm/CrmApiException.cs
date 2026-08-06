namespace Crab.Api.Integrations.Crm;

public abstract class CrmApiException(string message, Exception? innerException = null)
    : Exception(message, innerException);

public sealed class CrmApiDisabledException()
    : CrmApiException("CRM integration is disabled.");

public sealed class CrmApiUnavailableException(string message, Exception? innerException = null)
    : CrmApiException(message, innerException);

public sealed class CrmApiTimeoutException(string message, Exception? innerException = null)
    : CrmApiException(message, innerException);

public sealed class CrmApiBadResponseException(
    int statusCode,
    string message,
    Exception? innerException = null)
    : CrmApiException(message, innerException)
{
    public int StatusCode { get; } = statusCode;
}
