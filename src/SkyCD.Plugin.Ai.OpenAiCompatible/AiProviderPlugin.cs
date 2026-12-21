using SkyCD.Runtime.Environments.Management;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using SkyCD.Plugin.Ai.OpenAiCompatible.Configuration;
using SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;
using SkyCD.Plugin.Ai.OpenAiCompatible.Sources;
using SkyCD.Plugin.Ai.OpenAiCompatible.Views;
using SkyCD.SDK.UI.Configuration;
using Microsoft.Extensions.Logging;
using SkyCD.SDK.Localization;
using SkyCD.SDK.UI;
using SkyCD.SDK.ArtificialIntelligence;
using SkyCD.SDK.ArtificialIntelligence.Models;
using SkyCD.SDK.ArtificialIntelligence.Exceptions;
using SkyCD.UI.Localization;

namespace SkyCD.Plugin.Ai.OpenAiCompatible;

/// <summary>
/// Exposes an OpenAI-compatible service configured by the user.
/// </summary>
public sealed class AiProviderPlugin : IArtifactIntelligentServicesProviderCapability,
    IPluginConfigurationCapability
{
    /// <summary>Configuration page that edits the provider connection.</summary>
    public const string SettingsConfigurationId = "ai-provider";

    internal const string SettingsTitleKey = "plugins.ai.openaicompatible.window.options.title";

    private readonly AiProviderSettingsStore store;
    private readonly AiProviderClient client;
    private readonly IRuntimeManager? runtimes;

    private readonly ITranslationService? translations;

    public AiProviderPlugin(ILogger logger, IRuntimeManager runtimes, ITranslationService? translations = null, IUserInterfaceService? userInterface = null)
        : this(DefaultConfigurationPath(), logger: logger, translations: translations,
            providerInstallRoot: Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SkyCD", "ai-provider-installations"), runtimes: runtimes ?? throw new ArgumentNullException(nameof(runtimes)), userInterface: userInterface)
    {
    }

    internal AiProviderPlugin(string configurationPath, HttpClient? httpClient = null, ILogger? logger = null,
        ITranslationService? translations = null, string? providerInstallRoot = null, IRuntimeManager? runtimes = null, IUserInterfaceService? userInterface = null)
    {
        store = new AiProviderSettingsStore(configurationPath);
        ProviderInstallRoot = providerInstallRoot ?? Path.Combine(Path.GetDirectoryName(Path.GetFullPath(configurationPath))!, "ai-provider-installations");
        client = new AiProviderClient(httpClient, logger);
        this.translations = translations;
        this.runtimes = runtimes;
        ConfigurationPages = new Dictionary<string, IPluginConfigurationPage> { [SettingsConfigurationId] = new OptionsPage(this, userInterface) };
    }

    internal string ProviderInstallRoot { get; }

    public IReadOnlyList<AiProviderChoice> Providers => AiProviderCatalog.Providers;

    public IReadOnlyDictionary<string, IPluginConfigurationPage> ConfigurationPages { get; }

    private sealed class OptionsPage(AiProviderPlugin plugin, IUserInterfaceService? userInterface) : IPluginConfigurationPage
    {
        public string Title => LocalizationService.Current.Get(SettingsTitleKey);
        public string Group => LocalizationService.Current.Get(HostTextKeys.AiGroup);
        public int Order => -10;
        public Task OpenAsync(CancellationToken cancellationToken = default) =>
            userInterface?.AvailableConfigurationPages.TryGetValue($"plugin:skycd.ai-provider/{SettingsConfigurationId}", out var page) == true
                ? page.OpenAsync(cancellationToken) : Task.CompletedTask;
        public Task<IPluginConfigurationPageInstance> CreatePageAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IPluginConfigurationPageInstance>(new Instance(new AiProviderSettingsPageViewModel(plugin)));
        }
    }

    private sealed class Instance(AiProviderSettingsPageViewModel viewModel) : IPluginConfigurationPageInstance
    {
        private AiProviderSettingsView? view;
        public object Content => view ??= new AiProviderSettingsView(viewModel);
        public bool IsChanged => viewModel.IsChanged;
        public Task<bool> ValidateAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(viewModel.Validate());
        }
        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            viewModel.Commit();
            return Task.CompletedTask;
        }
        public void Dispose() => viewModel.Dispose();
    }

    public AiProviderSettings GetSettings() => store.Read();

    public IReadOnlyList<IArtificialIntelligenceService> AvailableAIServiceProviders
    {
        get
        {
            try
            {
                var settings = store.Read();
                if (!settings.Enabled)
                    return [];

                AiProviderSettingsValidator.Validate(settings, requireEnabled: true);
                var provider = AiProviderCatalog.Find(settings.ProviderId) ?? AiProviderCatalog.Default;
                var endpoint = AiProviderCatalog.BuildEndpoint(settings);
                return [new OpenAIService(this, ServiceId(settings), $"{provider.Name} · {settings.Model}",
                    settings.Model, new Uri(endpoint).GetLeftPart(UriPartial.Authority),
                    ReadServiceIcon(provider.IconKey))];
            }
            catch (Exception exception) when (exception is AiProviderException or IOException or UnauthorizedAccessException)
            {
                return [];
            }
        }
    }

    private async Task<AIResponse> AskAsync(string id, string text, string? instructions, AttachedFile[]? files,
        CancellationToken cancellationToken)
    {
        var settings = store.Read();
        if (!settings.Enabled || !string.Equals(ServiceId(settings), id, StringComparison.Ordinal))
        {
            throw new AiTargetUnavailableException();
        }

        try
        {
            var result = await client.AskAsync(settings, text, instructions, files, cancellationToken)
                .ConfigureAwait(false);
            return new AIResponse(result);
        }
        catch (AiProviderException exception)
        {
            throw ProviderTextFailures.FromProviderError(exception);
        }
    }

    private static string ServiceId(AiProviderSettings settings)
    {
        var identity = System.Text.Json.JsonSerializer.Serialize(new[]
        {
            settings.ProviderId, AiProviderCatalog.BuildEndpoint(settings), settings.Model
        });
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(identity)));
    }

    private static byte[] ReadServiceIcon(string? iconKey)
    {
        try
        {
            using var resource = ProviderIconLoader.OpenPng(iconKey, ProviderIconLoader.IsDarkTheme());
            if (resource is null)
                return [];

            using var bytes = new MemoryStream();
            resource.CopyTo(bytes);
            return bytes.ToArray();
        }
        catch (Exception exception) when (exception is IOException or ArgumentException or NotSupportedException
                                           or InvalidOperationException)
        {
            return [];
        }
    }

    private sealed class OpenAIService(AiProviderPlugin plugin, string id, string name, string model,
        string processingDestination, byte[] icon) : IArtificialIntelligenceService
    {
        public string Id => id;
        public string Name => name;
        public string Model => model;
        public AIReasoningLevel Reasoning => AIReasoningLevel.None;
        public bool? IsThinking => null;
        public long ContextWindow => 0;
        public byte[] Icon => icon;
        public string ProcessingLocation => processingDestination;
        public IReadOnlyList<string> AttachmentMediaTypes => ["image/*"];

        public Task<AIResponse> AskAsync(string text, string? instructions = null, AttachedFile[]? files = null,
            CancellationToken cancellationToken = default) =>
            plugin.AskAsync(Id, text, instructions, files, cancellationToken);
    }

    public void SaveSettings(AiProviderSettings settings)
    {
        AiProviderSettingsValidator.Validate(settings, requireEnabled: false);
        store.Write(settings);
    }

    public string BuildEndpointUrl(AiProviderSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return AiProviderCatalog.BuildEndpoint(settings);
    }

    public async Task<AiProviderConnectionResult> CheckConnectionAsync(AiProviderSettings settings,
        CancellationToken cancellationToken)
    {
        var result = await client.CheckConnectionAsync(settings, cancellationToken).ConfigureAwait(false);
        return result.Failure is { } failure ? result with { Message = DescribeFailure(failure) } : result;
    }

    internal string DescribeFailure(Exception exception)
    {
        if (exception is AiProviderHttpFailureException failure)
        {
            const string statusKey = "errors.http_status";
            if (translations?.Format(statusKey, failure.StatusCode) is { } status && status != statusKey)
            {
                return status;
            }
        }

        return translations?.FindExceptionTranslation(exception) ?? exception.Message;
    }

    public Task<IReadOnlyList<string>> ListModelsAsync(AiProviderSettings settings,
        CancellationToken cancellationToken) => client.ListModelsAsync(settings, cancellationToken);

    public Task<IReadOnlyList<string>> ListModelsAsync(AiProviderSettings settings, bool forceRefresh,
        CancellationToken cancellationToken) => client.ListModelsAsync(settings, forceRefresh, cancellationToken);

    public Task<string?> StartServerAsync(AiProviderSettings settings, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(settings);
        return AiProviderServerLauncher.StartAsync(settings, ProviderInstallRoot, runtimes, cancellationToken);
    }

    private static string DefaultConfigurationPath() => Path.Combine(
        System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData),
        "SkyCD", "ai-provider.json");
}
