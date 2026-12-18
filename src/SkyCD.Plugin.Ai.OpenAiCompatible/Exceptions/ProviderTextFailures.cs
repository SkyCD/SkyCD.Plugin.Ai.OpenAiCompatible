using System;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;
using SkyCD.SDK.Capabilities.ArtificialIntelligence.Exceptions;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

/// <summary>
/// Maps the provider's fixed failure messages to the shared machine-readable reason so the
/// Translation test can explain what happened without exposing provider output (issue #2563).
/// </summary>
internal static class ProviderTextFailures
{
    internal static AiGenerationException FromProviderError(AiProviderException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        var message = exception.Message;
        if (message.Contains("no longer configured", StringComparison.OrdinalIgnoreCase))
        {
            return new AiTargetUnavailableException(exception);
        }

        if (message.Contains("request timed out", StringComparison.OrdinalIgnoreCase))
        {
            return new AiTimedOutException(exception);
        }

        if (message.Contains("empty generated text", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("empty description", StringComparison.OrdinalIgnoreCase))
        {
            return new AiEmptyResultException(exception);
        }

        if (message.Contains("could not be reached", StringComparison.OrdinalIgnoreCase))
        {
            return new AiNetworkUnreachableException(exception);
        }

        if (TryParseStatus(message, out var status))
        {
            return status switch
            {
                401 => new AiAuthenticationRequiredException(exception),
                429 => new AiRateLimitedException(exception),
                400 or 402 or 403 or 404 or 422 => new AiRequestRejectedException(exception),
                _ => new AiUnknownFailureException(exception)
            };
        }

        return new AiUnknownFailureException(exception);
    }

    private static bool TryParseStatus(string message, out int status)
    {
        status = 0;
        const string marker = "the provider returned ";
        var start = message.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (start < 0)
        {
            return false;
        }

        var digits = message.Substring(start + marker.Length);
        var length = 0;
        while (length < digits.Length && char.IsAsciiDigit(digits[length]))
        {
            length++;
        }

        return length > 0 && length < digits.Length && digits[length] == ' ' &&
            int.TryParse(digits.AsSpan(0, length), out status);
    }
}
