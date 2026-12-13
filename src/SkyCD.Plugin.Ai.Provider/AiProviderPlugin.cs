using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using SkyCD.Plugin.Ai.Provider.Configuration;
using SkyCD.Plugin.Ai.Provider.Exceptions;
using SkyCD.Plugin.Ai.Provider.Models;
using SkyCD.Plugin.Ai.Provider.Sources;
using SkyCD.Plugin.Ai.Provider.Views;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.SDK.Capabilities.Logging;
using SkyCD.SDK.Localization;
using SkyCD.SDK.Services;
using SkyCD.SDK.Capabilities.AiText;
using SkyCD.SDK.Capabilities.Ai;
using SkyCD.UI.Localization;

namespace SkyCD.Plugin.Ai.Provider;

/// <summary>
/// Generates descriptions by calling an OpenAI-compatible provider selected by the user. It shares the
/// provider-neutral description contract with the ACP plugin, so host-side scan exclusions and file-size
/// limits apply to either implementation.
/// </summary>
public sealed class AiProviderPlugin : IDescriptionGeneratorCapability, IDescriptionGenerationPlanner, IAiTextGenerationCapability, IAiGenerationCapability,
    IPluginConfigurationCapability
{
    public const string PluginVersion = "1.0.0";

    /// <summary>Configuration page that edits the provider connection.</summary>
    public const string SettingsConfigurationId = "ai-provider";

    private static readonly DescriptionContextOptions ContextOptions =
        new(Filename: true, Metadata: false, Text: true, Images: true, Audio: false,
            MaxTextCharacters: 12000, MaxArtifactBytes: 4 * 1024 * 1024);

    private readonly AiProviderSettingsStore store;
    private readonly AiProviderClient client;
    private readonly IRuntimeService? runtimes;

    private readonly ITranslationProvider? translations;

    public AiProviderPlugin(ILogger logger, ITranslationProvider? translations = null, IRuntimeService? runtimes = null)
        : this(DefaultConfigurationPath(), logger: logger, translations: translations,
            providerInstallRoot: Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SkyCD", "ai-provider-installations"), runtimes: runtimes)
    {
    }

    internal AiProviderPlugin(string configurationPath, HttpClient? httpClient = null, ILogger? logger = null,
        ITranslationProvider? translations = null, string? providerInstallRoot = null, IRuntimeService? runtimes = null)
    {
        store = new AiProviderSettingsStore(configurationPath);
        ProviderInstallRoot = providerInstallRoot ?? Path.Combine(Path.GetDirectoryName(Path.GetFullPath(configurationPath))!, "ai-provider-installations");
        client = new AiProviderClient(httpClient, logger);
        this.translations = translations;
        this.runtimes = runtimes;
    }

    internal string ProviderInstallRoot { get; }

    public string ImplementationId => "provider";

    public string ImplementationName => "AI provider";

    public IReadOnlyList<AiProviderChoice> Providers => AiProviderCatalog.Providers;

    /// <inheritdoc />
    public IReadOnlyList<PluginConfigurationDescriptor> Configurations =>
        [new(SettingsConfigurationId, LocalizationService.Current.Get(HostTextKeys.AiProviderCategory),
            Group: LocalizationService.Current.Get(HostTextKeys.AiGroup), Order: -10)];

    /// <inheritdoc />
    public Task<PluginConfigurationPage> CreatePageAsync(PluginConfigurationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        if (!request.ConfigurationId.Equals(SettingsConfigurationId, StringComparison.OrdinalIgnoreCase))
        {
            var error = $"Unsupported configuration '{request.ConfigurationId}'.";
            return Task.FromResult(new PluginConfigurationPage(
                () => new TextBlock
                {
                    Text = error,
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap
                },
                _ => Task.FromResult(new PluginConfigurationResult { Success = false, Error = error })));
        }

        var viewModel = new AiProviderSettingsPageViewModel(this, request.CurrentSettings);
        return Task.FromResult(new PluginConfigurationPage(
            () => new AiProviderSettingsView(viewModel),
            token =>
            {
                token.ThrowIfCancellationRequested();
                return Task.FromResult(viewModel.Accept());
            },
            () => viewModel.Dispose()));
    }

    public DescriptionGenerationPlan GetPlan()
    {
        try
        {
            var settings = store.Read();
            var provider = AiProviderCatalog.Find(settings.ProviderId) ?? AiProviderCatalog.Default;
            if (!settings.Enabled)
            {
                return Unavailable(provider.Name, settings.Model,
                    "generation is disabled; configure and save the AI provider in Options");
            }

            AiProviderSettingsValidator.Validate(settings, requireEnabled: true);
            return new DescriptionGenerationPlan(true, provider.Name, PluginVersion, settings.Model,
                AiProviderCatalog.IsLoopback(settings) ? "local-inference" : "cloud", ContextOptions);
        }
        catch (AiProviderException exception)
        {
            return Unavailable("AI provider", null, DescribeFailure(exception));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Unavailable("AI provider", null, $"configuration cannot be read: {exception.GetType().Name}");
        }
    }

    public Task<GeneratedDescription> GenerateAsync(DescriptionContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        AiProviderSettings settings;
        try
        {
            settings = store.Read();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ProviderConfigurationReadFailureException(exception.GetType().Name);
        }

        return client.GenerateAsync(settings, context, cancellationToken);
    }

    public AiProviderSettings GetSettings() => store.Read();

    public IReadOnlyList<AiTextTarget> GetTargets()
    {
        try
        {
            var settings = store.Read();
            if (!settings.Enabled)
            {
                return [];
            }

            AiProviderSettingsValidator.Validate(settings, requireEnabled: true);
            var provider = AiProviderCatalog.Find(settings.ProviderId) ?? AiProviderCatalog.Default;
            var endpoint = AiProviderCatalog.BuildEndpoint(settings);
            return [new AiTextTarget(TextTargetId(settings), $"{provider.Name} · {settings.Model}",
                new Uri(endpoint).GetLeftPart(UriPartial.Authority))
            {
                Brand = provider.IconKey
            }];
        }
        catch (Exception exception) when (exception is AiProviderException or IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    public async Task<string> GenerateTextAsync(AiTextRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var settings = store.Read();
        if (!string.Equals(TextTargetId(settings), request.TargetId, StringComparison.Ordinal))
        {
            throw new AiTextGenerationException(AiTextFailureKind.TargetUnavailable,
                "the selected text-generation model is no longer configured");
        }

        try
        {
            return await client.GenerateTextAsync(settings, request, cancellationToken).ConfigureAwait(false);
        }
        catch (AiProviderException exception)
        {
            throw ProviderTextFailures.FromProviderError(exception);
        }
    }

    private static string TextTargetId(AiProviderSettings settings)
    {
        var identity = System.Text.Json.JsonSerializer.Serialize(new[]
        {
            settings.ProviderId, AiProviderCatalog.BuildEndpoint(settings), settings.Model
        });
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(identity)));
    }

    IReadOnlyList<AiGenerationTarget> IAiGenerationApi.GetTargets() => GetTargets()
        .Select(target => new AiGenerationTarget(target.Id, target.DisplayName, target.ProcessingDestination,
            ["text/plain"], ["text/plain"])
        {
            Brand = target.Brand,
            IconPaths = target.IconPaths
        })
        .ToArray();

    async Task<IReadOnlyList<AiContent>> IAiGenerationApi.GenerateAsync(AiGenerationRequest request,
        CancellationToken cancellationToken)
    {
        if (!request.OutputMediaTypes.Contains("text/plain", StringComparer.OrdinalIgnoreCase) ||
            request.Input.Any(part => part is not AiContent.Text text ||
                !text.MediaType.Equals("text/plain", StringComparison.OrdinalIgnoreCase)))
        {
            throw new UnsupportedProviderOutputMediaTypeException();
        }

        var input = string.Join("\n", request.Input.Cast<AiContent.Text>().Select(part => part.Value));
        var result = await GenerateTextAsync(new AiTextRequest(request.TargetId, request.Instructions, input),
            cancellationToken);
        return [new AiContent.Text(result)];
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

    public Task<string?> StartServerAsync(AiProviderSettings settings, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(settings);
        return AiProviderServerLauncher.StartAsync(settings, ProviderInstallRoot, runtimes, cancellationToken);
    }

    private static DescriptionGenerationPlan Unavailable(string providerName, string? model, string reason) =>
        new(false, providerName, PluginVersion, model, "unknown", ContextOptions, reason);

    private static string DefaultConfigurationPath() => Path.Combine(
        System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData),
        "SkyCD", "ai-provider.json");
}
