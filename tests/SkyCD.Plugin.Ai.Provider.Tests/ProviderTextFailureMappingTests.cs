using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Ai.Provider.Exceptions;
using SkyCD.Plugin.Ai.Provider.Models;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Plugin.Ai.Provider.Tests;

/// <summary>Issue #2563: provider failures surface a machine-readable reason for the Translation test.</summary>
public sealed class ProviderTextFailureMappingTests
{
    [Theory]
    [InlineData("the selected text-generation model is no longer configured", AiFailureKind.TargetUnavailable)]
    [InlineData("the provider request timed out", AiFailureKind.TimedOut)]
    [InlineData("the provider returned empty generated text", AiFailureKind.EmptyResult)]
    [InlineData("the provider returned an empty description", AiFailureKind.EmptyResult)]
    [InlineData("the provider could not be reached (No such host is known.)", AiFailureKind.NetworkUnreachable)]
    [InlineData("the provider returned 401 Unauthorized", AiFailureKind.AuthenticationRequired)]
    [InlineData("the provider returned 403 Forbidden: bad key", AiFailureKind.RequestRejected)]
    [InlineData("the provider returned 429 Too Many Requests", AiFailureKind.RateLimited)]
    [InlineData("the provider returned 400 Bad Request", AiFailureKind.RequestRejected)]
    [InlineData("the provider returned 500 Internal Server Error", AiFailureKind.Unknown)]
    [InlineData("the provider returned junk", AiFailureKind.Unknown)]
    [InlineData("something entirely different", AiFailureKind.Unknown)]
    public void ProviderErrorsMapToFailureKinds(string message, AiFailureKind kind)
    {
        var cause = new TestAiProviderException(message);
        var failure = ProviderTextFailures.FromProviderError(cause);

        Assert.Equal(kind, failure.Kind);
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

        var exception = await Assert.ThrowsAsync<AiGenerationException>(() =>
            service.AskAsync("Hello", "Translate.", cancellationToken: CancellationToken.None));

        Assert.Equal(AiFailureKind.TargetUnavailable, exception.Kind);
    }
}

file sealed class TestAiProviderException(string reason) : AiProviderException(reason);
