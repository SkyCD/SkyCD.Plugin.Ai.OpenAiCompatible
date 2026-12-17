using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Ai.OpenAiCompatible.Configuration;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;
using SkyCD.UI.Controls.Selectors.MultiSelectDropdown;
using SkyCD.UI.Localization;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Tests;

public sealed class AiProviderSettingsPageViewModelTests : IDisposable
{
    private readonly TestWorkspace workspace = new();

    public void Dispose() => workspace.Dispose();

    private string configurationPath => Path.Combine(workspace.Root, "provider.json");

    private AiProviderPlugin CreatePlugin() => new(configurationPath);

    [Fact]
    public void Configurations_ExposeTheProviderSettingsPage()
    {
        var plugin = CreatePlugin();

        var configuration = Assert.Single(plugin.Configurations);

        Assert.Equal(AiProviderPlugin.SettingsConfigurationId, configuration.ConfigurationId);
        Assert.Equal(LocalizationService.Current.Get(AiProviderPlugin.SettingsTitleKey), configuration.Title);
        Assert.Equal(LocalizationService.Current.Get(HostTextKeys.AiGroup), configuration.Group);
        Assert.Equal(-10, configuration.Order);
    }

    [Fact]
    public void LoadsSavedSettingsAndSeedsSuggestedModels()
    {
        var plugin = CreatePlugin();
        plugin.SaveSettings(new AiProviderSettings
        {
            ProviderId = "ollama",
            Protocol = "http",
            Address = "127.0.0.1",
            Port = 11434,
            Model = "qwen3",
            Enabled = true
        });

        using var page = new AiProviderSettingsPageViewModel(plugin, new Dictionary<string, string?>());

        Assert.Equal(AiProviderCatalog.Providers.Count, page.AiProviders.Count);
        Assert.Equal("ollama", page.SelectedAiProvider?.Id);
        Assert.Equal("http", page.AiProviderProtocol);
        Assert.Equal("127.0.0.1", page.AiProviderAddress);
        Assert.Equal(11434, page.AiProviderPort);
        Assert.Equal("qwen3", page.AiProviderModel);
        Assert.Contains("qwen3", page.AiProviderModels);
        Assert.Equal("http://127.0.0.1:11434/v1", page.AiProviderEndpointUrl);
        Assert.True(page.AiProviderCanStartServer);
    }

    [Fact]
    public void ProviderPicker_GroupsProvidersIntoLocalCloudAndOthersSections()
    {
        var plugin = CreatePlugin();
        using var page = new AiProviderSettingsPageViewModel(plugin, new Dictionary<string, string?>());
        var localServers = LocalizationService.Current.Get(
            "plugins.ai.openaicompatible.window.options.provider_groups.local_servers");
        var cloudProviders = LocalizationService.Current.Get(
            "plugins.ai.openaicompatible.window.options.provider_groups.cloud_providers");
        var others = LocalizationService.Current.Get(
            "plugins.ai.openaicompatible.window.options.provider_groups.others");
        var localCount = AiProviderCatalog.Providers.Count(provider =>
            provider.Section == AiProviderSection.LocalServers);
        var cloudCount = AiProviderCatalog.Providers.Count(provider =>
            provider.Section == AiProviderSection.CloudProviders);

        Assert.Equal(localServers, Assert.IsType<SelectionSectionHeader>(page.AiProviderItems[0]).Label);
        Assert.All(page.AiProviderItems.Skip(1).Take(localCount).Cast<AiProviderChoice>(),
            choice => Assert.Equal(AiProviderSection.LocalServers, choice.Section));
        Assert.Equal(cloudProviders, Assert.IsType<SelectionSectionHeader>(page.AiProviderItems[1 + localCount]).Label);
        Assert.All(page.AiProviderItems.Skip(2 + localCount).Take(cloudCount).Cast<AiProviderChoice>(),
            choice => Assert.Equal(AiProviderSection.CloudProviders, choice.Section));
        Assert.Equal(others, Assert.IsType<SelectionSectionHeader>(
            page.AiProviderItems[2 + localCount + cloudCount]).Label);
        Assert.Equal("custom", Assert.IsType<AiProviderChoice>(page.AiProviderItems[^1]).Id);
        Assert.Equal(AiProviderCatalog.Providers.Count + 3, page.AiProviderItems.Count);
        Assert.Equal(AiProviderCatalog.Providers.Count, page.AiProviderItems.OfType<AiProviderChoice>().Count());
    }

    [Fact]
    public void ProviderPicker_RebuildsSectionsWhenProvidersChange()
    {
        var plugin = CreatePlugin();
        using var page = new AiProviderSettingsPageViewModel(plugin, new Dictionary<string, string?>());

        page.AiProviders.Clear();
        page.AiProviders.Add(new AiProviderChoice("only", "Only", "http", "127.0.0.1", 9, null, false,
            Section: AiProviderSection.Others));
        page.AiProviders.Add(new AiProviderChoice("cloud-only", "Cloud Only", "https", "api.example.com", 443,
            "model", false, Section: AiProviderSection.CloudProviders));

        Assert.Collection(page.AiProviderItems,
            item => Assert.Equal(
                LocalizationService.Current.Get("plugins.ai.openaicompatible.window.options.provider_groups.cloud_providers"),
                Assert.IsType<SelectionSectionHeader>(item).Label),
            item => Assert.Equal("cloud-only", Assert.IsType<AiProviderChoice>(item).Id),
            item => Assert.Equal(
                LocalizationService.Current.Get("plugins.ai.openaicompatible.window.options.provider_groups.others"),
                Assert.IsType<SelectionSectionHeader>(item).Label),
            item => Assert.Equal("only", Assert.IsType<AiProviderChoice>(item).Id));
    }

    [Fact]
    public void SelectingProvider_AppliesPresetDefaultsAndEndpoint()
    {
        var plugin = CreatePlugin();
        using var page = new AiProviderSettingsPageViewModel(plugin, new Dictionary<string, string?>());

        page.SelectedAiProvider = page.AiProviders.Single(provider => provider.Id == "ollama");

        var ollama = AiProviderCatalog.Find("ollama")!;
        Assert.Equal(11434, page.AiProviderPort);
        Assert.Equal("llama3.2", page.AiProviderModel);
        Assert.Equal(ollama.SuggestedModels, page.AiProviderModels);
        Assert.Equal("http://127.0.0.1:11434/v1", page.AiProviderEndpointUrl);
        Assert.True(page.AiProviderCanStartServer);
    }

    [Fact]
    public void SelectingProviderWithoutDefaults_ClearsModelAndDisablesServer()
    {
        var plugin = CreatePlugin();
        using var page = new AiProviderSettingsPageViewModel(plugin, new Dictionary<string, string?>());

        page.SelectedAiProvider = page.AiProviders.Single(provider => provider.Id == "custom");

        Assert.Empty(page.AiProviderModels);
        Assert.Equal(string.Empty, page.AiProviderModel);
        Assert.False(page.AiProviderCanStartServer);
    }

    [Fact]
    public void EditingProtocolAddressAndPort_UpdatesTheEndpoint()
    {
        var plugin = CreatePlugin();
        using var page = new AiProviderSettingsPageViewModel(plugin, new Dictionary<string, string?>());

        page.AiProviderAddress = "192.168.1.50";
        page.AiProviderPort = 8000;

        Assert.Equal("http://192.168.1.50:8000/v1", page.AiProviderEndpointUrl);

        page.AiProviderProtocol = "https";

        Assert.Equal("https://192.168.1.50:8000/v1", page.AiProviderEndpointUrl);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(70000, 65535)]
    public void Port_IsClampedToTheSupportedRange(int entered, int expected)
    {
        var plugin = CreatePlugin();
        using var page = new AiProviderSettingsPageViewModel(plugin, new Dictionary<string, string?>());

        page.AiProviderPort = entered;

        Assert.Equal(expected, page.AiProviderPort);
    }

    [Fact]
    public void ApiKeyHelp_FollowsProviderSelection()
    {
        var plugin = CreatePlugin();
        using var page = new AiProviderSettingsPageViewModel(plugin, new Dictionary<string, string?>());

        page.SelectedAiProvider = page.AiProviders.Single(provider => provider.Id == "llamacpp");

        Assert.Equal(AiProviderCatalog.Find("llamacpp")!.ApiKeyHelpUrl, page.ApiKeyHelpUrl);
        Assert.True(page.ShowApiKeyHelp);
        Assert.True(page.OpenAiProviderApiKeyHelpCommand.CanExecute(null));

        page.SelectedAiProvider = page.AiProviders.Single(provider => provider.Id == "jan");

        Assert.Null(page.ApiKeyHelpUrl);
        Assert.False(page.ShowApiKeyHelp);
        Assert.False(page.OpenAiProviderApiKeyHelpCommand.CanExecute(null));
    }

    [Fact]
    public void SelectingCloudProvider_AppliesPresetDefaultsAndRequestsAnApiKey()
    {
        var plugin = CreatePlugin();
        using var page = new AiProviderSettingsPageViewModel(plugin, new Dictionary<string, string?>());

        page.SelectedAiProvider = page.AiProviders.Single(provider => provider.Id == "openai");

        Assert.Equal("https", page.AiProviderProtocol);
        Assert.Equal("api.openai.com", page.AiProviderAddress);
        Assert.Equal(443, page.AiProviderPort);
        Assert.Equal("gpt-4.1-mini", page.AiProviderModel);
        Assert.Contains("gpt-4.1-mini", page.AiProviderModels);
        Assert.Equal("https://api.openai.com:443/v1", page.AiProviderEndpointUrl);
        Assert.False(page.AiProviderCanStartServer);
        Assert.True(page.ModelDiscoveryTask.IsCompleted);
        Assert.Equal(
            LocalizationService.Current.Get("plugins.ai.openaicompatible.window.options.cloud_models.api_key_required"),
            page.ConnectionStatus);
    }

    [Fact]
    public async Task CloudProvider_LoadsModelsAutomaticallyAndRefreshBypassesCache()
    {
        var responses = 0;
        var handler = new StubHandler(_ => Json(++responses == 1
            ? """{"data":[{"id":"z-model"},{"id":"a-model"}]}"""
            : """{"data":[{"id":"refreshed-model"}]}"""));
        var plugin = new AiProviderPlugin(configurationPath, new HttpClient(handler));
        using var page = new AiProviderSettingsPageViewModel(plugin, new Dictionary<string, string?>());

        page.SelectedAiProvider = page.AiProviders.Single(provider => provider.Id == "openai");
        Assert.Equal(0, handler.Calls);
        page.AiProviderApiKey = "cloud-secret";
        page.OnProviderCredentialsCommitted();
        await page.ModelDiscoveryTask;

        Assert.Equal(1, handler.Calls);
        Assert.Equal("https://api.openai.com/v1/models",
            handler.LastRequest!.RequestUri!.ToString());
        Assert.Equal("Bearer cloud-secret", handler.LastRequest.Headers.Authorization!.ToString());
        Assert.Equal(new[] { "a-model", "z-model" }, page.AiProviderModels);
        Assert.Equal("a-model", page.AiProviderModel);
        Assert.Equal(
            LocalizationService.Current.Format(HostTextKeys.AiProviderModelsLoaded, 2),
            page.ConnectionStatus);
        Assert.False(page.ShowAlert);

        page.OnProviderCredentialsCommitted();
        await page.ModelDiscoveryTask;
        Assert.Equal(1, handler.Calls);

        await page.RefreshAiProviderModelsCommand.ExecuteAsync(null);

        Assert.Equal(2, handler.Calls);
        Assert.Equal(new[] { "refreshed-model" }, page.AiProviderModels);
        Assert.Equal("refreshed-model", page.AiProviderModel);
    }

    [Fact]
    public async Task CloudProvider_WhenModelDiscoveryFails_ShowsTheErrorAndKeepsModels()
    {
        var handler = new StubHandler(_ => Json("""{"error":{"message":"bad key"}}""",
            HttpStatusCode.Unauthorized));
        var plugin = new AiProviderPlugin(configurationPath, new HttpClient(handler));
        using var page = new AiProviderSettingsPageViewModel(plugin, new Dictionary<string, string?>());
        page.SelectedAiProvider = page.AiProviders.Single(provider => provider.Id == "openai");
        page.AiProviderApiKey = "bad-secret";

        page.OnProviderCredentialsCommitted();
        await page.ModelDiscoveryTask;

        Assert.Equal(1, handler.Calls);
        Assert.True(page.ShowAlert);
        Assert.Contains("401", page.AlertMessage);
        Assert.Equal(page.AlertMessage, page.ConnectionStatus);
        Assert.Contains("gpt-4.1-mini", page.AiProviderModels);
    }

    [Fact]
    public void Accept_PersistsEnabledSettingsAndKeepsHostSettings()
    {
        var plugin = CreatePlugin();
        var current = new Dictionary<string, string?> { ["unrelated"] = "value" };
        using var page = new AiProviderSettingsPageViewModel(plugin, current);

        page.SelectedAiProvider = page.AiProviders.Single(provider => provider.Id == "ollama");
        page.AiProviderModel = "custom-model";

        var result = page.Accept();

        Assert.True(result.Success);
        Assert.Same(current, result.Settings);
        var saved = plugin.GetSettings();
        Assert.True(saved.Enabled);
        Assert.Equal("ollama", saved.ProviderId);
        Assert.Equal("custom-model", saved.Model);
        Assert.Equal(11434, saved.Port);
    }

    [Fact]
    public void Accept_InvalidAddress_ReportsTheErrorWithoutSaving()
    {
        var plugin = CreatePlugin();
        using var page = new AiProviderSettingsPageViewModel(plugin, new Dictionary<string, string?>());
        page.SelectedAiProvider = page.AiProviders.Single(provider => provider.Id == "ollama");
        page.AiProviderAddress = "http://127.0.0.1";

        var result = page.Accept();

        Assert.False(result.Success);
        Assert.Equal(result.Error, page.AlertMessage);
        Assert.True(page.ShowAlert);
        Assert.False(plugin.GetSettings().Enabled);
        Assert.False(File.Exists(configurationPath));
    }

    private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) => new(status)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json")
    };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Calls++;
            LastRequest = request;
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(respond(request));
        }
    }
}
