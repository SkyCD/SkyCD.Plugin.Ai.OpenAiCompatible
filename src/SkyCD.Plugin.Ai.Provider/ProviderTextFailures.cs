using System;
using SkyCD.Plugin.Ai.Provider.Exceptions;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;

namespace SkyCD.Plugin.Ai.Provider;

/// <summary>
/// Maps the provider's fixed failure messages to the shared machine-readable reason so the
/// Translation test can explain what happened without exposing provider output (issue #2563).
/// </summary>
internal static class ProviderTextFailures
{
    internal static AiGenerationException FromProviderError(AiProviderException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return new AiGenerationException(Classify(exception.Message), exception.Message, exception);
    }

    internal static AiFailureKind Classify(string message)
    {
        if (message.Contains("no longer configured", StringComparison.OrdinalIgnoreCase))
        {
            return AiFailureKind.TargetUnavailable;
        }

        if (message.Contains("request timed out", StringComparison.OrdinalIgnoreCase))
        {
            return AiFailureKind.TimedOut;
        }

        if (message.Contains("empty generated text", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("empty description", StringComparison.OrdinalIgnoreCase))
        {
            return AiFailureKind.EmptyResult;
        }

        if (message.Contains("could not be reached", StringComparison.OrdinalIgnoreCase))
        {
            return AiFailureKind.NetworkUnreachable;
        }

        if (TryParseStatus(message, out var status))
        {
            return status switch
            {
                401 => AiFailureKind.AuthenticationRequired,
                429 => AiFailureKind.RateLimited,
                400 or 402 or 403 or 404 or 422 => AiFailureKind.RequestRejected,
                _ => AiFailureKind.Unknown
            };
        }

        return AiFailureKind.Unknown;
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
