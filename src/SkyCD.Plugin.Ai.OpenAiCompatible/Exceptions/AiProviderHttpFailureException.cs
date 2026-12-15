namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class AiProviderHttpFailureException(int statusCode, string? reasonPhrase, string? providerMessage) : AiProviderException($"the provider returned {statusCode} {reasonPhrase}" + (providerMessage is null ? string.Empty : $": {providerMessage}"))
{
    public int StatusCode { get; } = statusCode;
}
