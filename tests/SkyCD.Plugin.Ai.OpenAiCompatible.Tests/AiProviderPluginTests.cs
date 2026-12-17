using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;
using SkyCD.TestSupport;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Tests;

public sealed class AiProviderPluginTests : IDisposable
{
    private readonly TestWorkspace workspace = new();

    public void Dispose()
    {
        workspace.Dispose();
    }

    private string directory => workspace.Root;

    private AiProviderPlugin CreatePlugin() => new(Path.Combine(directory, "provider.json"));

    [Fact]
    public void Plugin_ListsProviderPresets()
    {
        var plugin = CreatePlugin();

        Assert.Contains(plugin.Providers, provider => provider.Id == "ollama");
        Assert.Contains(plugin.Providers, provider => provider.Id == "colibri");
    }

    [Fact]
    public void AvailableServices_WhenNotConfigured_ReportsDisabled()
    {
        var plugin = CreatePlugin();

        Assert.Empty(plugin.AvailableAIServiceProviders);
    }

    [Fact]
    public void AvailableServices_WhenLocalProviderEnabled_ReportsLocalInference()
    {
        var plugin = CreatePlugin();
        plugin.SaveSettings(new AiProviderSettings { Enabled = true });

        var service = Assert.Single(plugin.AvailableAIServiceProviders);
        Assert.Equal("Ollama · llama3.2", service.Name);
        Assert.Equal("http://127.0.0.1:11434", service.ProcessingLocation);
        Assert.Equal("llama3.2", service.Model);
        Assert.Contains("image/*", service.AttachmentMediaTypes);
    }

    [Fact]
    public void AvailableServices_WhenCustomRemoteAddress_ReportsCloudDestination()
    {
        var plugin = CreatePlugin();
        plugin.SaveSettings(new AiProviderSettings
        {
            Enabled = true,
            ProviderId = "custom",
            Protocol = "http",
            Address = "192.168.1.50",
            Port = 8000,
            Model = "local-model"
        });

        Assert.Equal("http://192.168.1.50:8000", Assert.Single(plugin.AvailableAIServiceProviders).ProcessingLocation);
    }

    [Fact]
    public void AvailableServices_WhenConfigurationInvalid_ReportsUnavailable()
    {
        var plugin = CreatePlugin();
        workspace.CreateFile("provider.json", "{ broken");

        Assert.Empty(plugin.AvailableAIServiceProviders);
    }

    [Fact]
    public void SaveSettings_WhenModelMissing_Throws()
    {
        var plugin = CreatePlugin();

        Assert.ThrowsAny<AiProviderException>(() =>
            plugin.SaveSettings(new AiProviderSettings { Model = string.Empty }));
    }

    [Fact]
    public void BuildEndpointUrl_IncludesVersionPath()
    {
        var plugin = CreatePlugin();

        var url = plugin.BuildEndpointUrl(new AiProviderSettings());

        Assert.Equal("http://127.0.0.1:11434/v1", url);
    }

    [Fact]
    public void BuildEndpointUrl_IncludesCloudProviderBasePath()
    {
        var plugin = CreatePlugin();

        var url = plugin.BuildEndpointUrl(new AiProviderSettings
        {
            ProviderId = "openai",
            Protocol = "https",
            Address = "api.openai.com",
            Port = 443,
            Model = "gpt-4.1-mini"
        });

        Assert.Equal("https://api.openai.com:443/v1", url);
    }

    [Fact]
    public async Task StartServerAsync_WhenProviderDoesNotSupportIt_ReturnsMessage()
    {
        var plugin = CreatePlugin();

        var error = await plugin.StartServerAsync(new AiProviderSettings { ProviderId = "llamacpp" },
            CancellationToken.None);

        Assert.NotNull(error);
        Assert.Contains("does not support", error);
    }

    [Fact]
    public async Task StartServerAsync_WhenProviderUnknown_ReturnsMessage()
    {
        var plugin = CreatePlugin();

        var error = await plugin.StartServerAsync(new AiProviderSettings { ProviderId = "nope" },
            CancellationToken.None);

        Assert.Equal("Select a supported provider.", error);
    }
}
