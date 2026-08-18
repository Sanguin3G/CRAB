namespace Crab.Api.AI;

public sealed class AiConfigurationException(string message) : Exception(message);

public sealed class AiProviderException(string message, Exception innerException) : Exception(message, innerException);

public sealed class AiRequestException(string message) : Exception(message);
