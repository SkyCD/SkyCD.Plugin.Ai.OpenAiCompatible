using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;
using SkyCD.SDK.Capabilities.ArtificialIntelligence.Exceptions;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Tests;

/// <summary>Issue #2563: provider failures surface a machine-readable reason for the Translation test.</summary>
public sealed class ProviderTextFailureMappingTests
{
    [Theory]
    [InlineData("the selected text-generation model is no longer configured", typeof(AiTargetUnavailableException))]
    [InlineData("the provider request timed out", typeof(AiTimedOutException))]
    [InlineData("the provider returned empty generated text", typeof(AiEmptyResultException))]
    [InlineData("the provider returned an empty description", typeof(AiEmptyResultException))]
    [InlineData("the provider could not be reached (No such host is known.)", typeof(AiNetworkUnreachableException))]
    [InlineData("the provider returned 401 Unauthorized", typeof(AiAuthenticationRequiredException))]
    [InlineData("the provider returned 403 Forbidden: bad key", typeof(AiRequestRejectedException))]
    [InlineData("the provider returned 429 Too Many Requests", typeof(AiRateLimitedException))]
    [InlineData("the provider returned 400 Bad Request", typeof(AiRequestRejectedException))]
    [InlineData("the provider returned 500 Internal Server Error", typeof(AiUnknownFailureException))]
    [InlineData("the provider returned junk", typeof(AiUnknownFailureException))]
    [InlineData("something entirely different", typeof(AiUnknownFailureException))]
    public void ProviderErrorsMapToFailureTypes(string message, Type expectedType)
    {
        var cause = new TestAiProviderException(message);
        var failure = ProviderTextFailures.FromProviderError(cause);

        Assert.IsType(expectedType, failure);
        Assert.Same(cause, failure.InnerException);
    }

    [Fact]
    public async Task StaleTargetReportsUnavailable()
    {
        using var workspace = new TestWorkspace();
        var preset = AiProviderCatalog.Find("ollama")!;
        var plugin = new AiProviderPlugin(Path.Combine(workspace.Root, "provider.json"));
        plugin.SaveSettings(new AiProviderSettings
        {
            ProviderId = "ollama",
            Protocol = "http",
            Address = preset.Address,
            Port = preset.Port,
            Model = "test-model",
            Enabled = true
        });

        var service = Assert.Single(plugin.AvailableAIServiceProviders);
        plugin.SaveSettings(plugin.GetSettings() with { Model = "changed" });

        await Assert.ThrowsAsync<AiTargetUnavailableException>(() =>
            service.AskAsync("Hello", "Translate.", cancellationToken: CancellationToken.None));

    }
}

file sealed class TestAiProviderException(string reason) : AiProviderException(reason);
