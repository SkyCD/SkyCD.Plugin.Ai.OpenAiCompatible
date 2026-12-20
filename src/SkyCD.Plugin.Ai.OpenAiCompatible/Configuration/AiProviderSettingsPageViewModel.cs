using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;
using SkyCD.Plugin.Ai.OpenAiCompatible.Sources;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.UI.Controls.Selectors.MultiSelectDropdown;
using SkyCD.UI.Localization;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Configuration;

/// <summary>
/// Edits the OpenAI-compatible provider connection shown as a plugin configuration page in Options.
/// Accepting the draft validates and persists it through the plugin, which enables generation.
/// </summary>
public sealed partial class AiProviderSettingsPageViewModel : ObservableObject, IDisposable
{
    private const string ProviderGroupsKey = "plugins.ai.openaicompatible.window.options.provider_groups.";
    private const string CloudModelsKey = "plugins.ai.openaicompatible.window.options.cloud_models.";
    private readonly AiProviderPlugin plugin;
    private readonly CancellationTokenSource lifetime = new();
    private AiProviderSettings savedSettings = new();
    private bool applying;
    private CancellationTokenSource? modelDiscoveryCancellation;
    private int modelDiscoveryVersion;
    private Task modelDiscoveryTask = Task.CompletedTask;
    private string? lastAutoDiscoveryKey;

    public AiProviderSettingsPageViewModel(AiProviderPlugin plugin)
    {
        this.plugin = plugin ?? throw new ArgumentNullException(nameof(plugin));

        foreach (var provider in plugin.Providers)
        {
            AiProviders.Add(provider);
        }

        AiProviders.CollectionChanged += OnAiProvidersChanged;
        RebuildAiProviderItems();

        try
        {
            ApplySettings(plugin.GetSettings());
        }
        catch (Exception exception) when (IsProviderFailure(exception))
        {
            AlertMessage = LocalizationService.Current.Format(HostTextKeys.AiProviderLoadError, plugin.DescribeFailure(exception));
            ApplySettings(new AiProviderSettings());
        }
    }

    public ObservableCollection<AiProviderChoice> AiProviders { get; } = [];
    public ObservableCollection<object> AiProviderItems { get; } = [];
    public ObservableCollection<string> AiProviderProtocols { get; } = ["http", "https"];
    public ObservableCollection<string> AiProviderModels { get; } = [];

    [ObservableProperty] private AiProviderChoice? selectedAiProvider;
    [ObservableProperty] private string aiProviderProtocol = "https";
    [ObservableProperty] private string aiProviderAddress = string.Empty;
    [ObservableProperty] private string? addressValidationMessage;
    [ObservableProperty] private int aiProviderPort = 443;
    [ObservableProperty] private string aiProviderApiKey = string.Empty;
    [ObservableProperty] private string aiProviderEndpointUrl = string.Empty;
    [ObservableProperty] private string aiProviderModel = string.Empty;
    [ObservableProperty] private bool aiProviderResizeLargeImages = true;
    [ObservableProperty] private bool canStartServer;
    [ObservableProperty] private string connectionStatus = string.Empty;
    [ObservableProperty] private string alertMessage = string.Empty;
    [ObservableProperty] private bool isBusy;

    public bool ShowAlert => !string.IsNullOrWhiteSpace(AlertMessage);

    public bool AiProviderCanStartServer => CanStartServer && !IsBusy;

    public bool CanUseActions => !IsBusy;

    internal Task ModelDiscoveryTask => modelDiscoveryTask;

    private void OnAiProvidersChanged(object? sender, NotifyCollectionChangedEventArgs e) => RebuildAiProviderItems();

    private void RebuildAiProviderItems()
    {
        AiProviderItems.Clear();
        if (AiProviders.Count == 0)
        {
            return;
        }

        AddProviderSection("local_servers",
            AiProviders.Where(provider => provider.Section == AiProviderSection.LocalServers));
        AddProviderSection("cloud_providers",
            AiProviders.Where(provider => provider.Section == AiProviderSection.CloudProviders));
        AddProviderSection("others",
            AiProviders.Where(provider => provider.Section == AiProviderSection.Others));
    }

    private void AddProviderSection(string titleKey, IEnumerable<AiProviderChoice> providers)
    {
        var sectionProviders = providers.ToArray();
        if (sectionProviders.Length == 0)
        {
            return;
        }

        AiProviderItems.Add(new SelectionSectionHeader(LocalizationService.Current.Get(ProviderGroupsKey + titleKey)));
        foreach (var provider in sectionProviders)
        {
            AiProviderItems.Add(provider);
        }
    }

    private IAiProvider? SelectedDefinition => AiProviderCatalog.FindDefinition(SelectedAiProvider);

    public string? ProviderSource => SelectedDefinition?.Source;
    public bool ShowProviderSource => IsLaunchable(ProviderSource);
    public bool CanDetectProvider => CanUseActions && ShowProviderSource;
    public bool CanManageProvider => CanUseActions && SelectedDefinition?.InstallerName is not null;
    public string ProviderInstallSource => SelectedDefinition?.InstallerName is { } name
        ? LocalizationService.Current.Format("plugins.ai.openaicompatible.window.options.provider_installation.source", name)
        : LocalizationService.Current.Get("plugins.ai.openaicompatible.window.options.provider_installation.unsupported");

    [ObservableProperty] private string providerInstallStatus = string.Empty;

    /// <summary>Help page for the selected provider's API key, or null when it has no key concept.</summary>
    public string? ApiKeyHelpUrl => SelectedAiProvider?.ApiKeyHelpUrl;

    public bool ShowApiKeyHelp => IsLaunchable(ApiKeyHelpUrl);

    public bool IsChanged => BuildSettings(savedSettings.Enabled) != savedSettings;

    public bool Validate()
    {
        try
        {
            ValidateAddress();
            AiProviderSettingsValidator.Validate(BuildSettings(enabled: true), requireEnabled: false);
            AlertMessage = string.Empty;
            return true;
        }
        catch (Exception exception) when (IsProviderFailure(exception))
        {
            AlertMessage = plugin.DescribeFailure(exception);
            return false;
        }
    }

    public void Commit()
    {
        try
        {
            var updated = BuildSettings(enabled: true);
            plugin.SaveSettings(updated);
            savedSettings = updated;
            AlertMessage = string.Empty;
        }
        catch (Exception exception) when (IsProviderFailure(exception))
        {
            AlertMessage = plugin.DescribeFailure(exception);
            throw;
        }
    }

    private void ApplySettings(AiProviderSettings settings)
    {
        savedSettings = settings;
        applying = true;
        try
        {
            SelectedAiProvider = AiProviders.FirstOrDefault(provider =>
                                    string.Equals(provider.Id, settings.ProviderId, StringComparison.OrdinalIgnoreCase))
                                ?? AiProviders.FirstOrDefault();
            AiProviderProtocol = settings.Protocol;
            AiProviderAddress = settings.Address;
            AiProviderPort = settings.Port;
            AiProviderApiKey = settings.ApiKey;
            AiProviderModels.Clear();
            if (SelectedAiProvider?.SuggestedModels is { Count: > 0 } suggestedModels)
            {
                foreach (var model in suggestedModels)
                {
                    AddModel(model);
                }
            }

            AiProviderModel = settings.Model;
            AddModel(settings.Model);
            AiProviderResizeLargeImages = settings.ResizeLargeImages;
            CanStartServer = SelectedAiProvider?.CanStartServer == true;
            ConnectionStatus = LocalizationService.Current.Get(HostTextKeys.AiProviderNotChecked);
        }
        finally
        {
            applying = false;
        }

        UpdateEndpointUrl();
        lastAutoDiscoveryKey = null;
        StartModelDiscovery(forceRefresh: false, automatic: true);
    }

    private AiProviderSettings BuildSettings(bool enabled) => savedSettings with
    {
        ProviderId = SelectedAiProvider?.Id ?? savedSettings.ProviderId,
        Protocol = AiProviderProtocol,
        Address = AiProviderAddress?.Trim() ?? string.Empty,
        Port = AiProviderPort,
        ApiKey = AiProviderApiKey ?? string.Empty,
        Model = AiProviderModel?.Trim() ?? string.Empty,
        ResizeLargeImages = AiProviderResizeLargeImages,
        Enabled = enabled
    };

    private void UpdateEndpointUrl()
    {
        var settings = BuildSettings(enabled: false);
        AiProviderEndpointUrl = plugin.BuildEndpointUrl(settings);
    }

    private void AddModel(string? model)
    {
        if (!string.IsNullOrWhiteSpace(model) &&
            !AiProviderModels.Contains(model, StringComparer.OrdinalIgnoreCase))
        {
            AiProviderModels.Add(model);
        }
    }

    private void ReplaceModels(IReadOnlyList<string> models)
    {
        AiProviderModels.Clear();
        foreach (var model in models)
        {
            AddModel(model);
        }

        if (!AiProviderModels.Contains(AiProviderModel, StringComparer.OrdinalIgnoreCase))
        {
            AiProviderModel = AiProviderModels.FirstOrDefault() ?? AiProviderModel;
        }
    }

    [RelayCommand(CanExecute = nameof(CanUseActions))]
    private async Task CheckAiProviderConnectionAsync()
    {
        CancelModelDiscovery();
        IsBusy = true;
        AlertMessage = string.Empty;
        ConnectionStatus = LocalizationService.Current.Get(HostTextKeys.AiProviderChecking);
        try
        {
            var result = await plugin.CheckConnectionAsync(BuildSettings(enabled: true), lifetime.Token);
            ConnectionStatus = result.Message;
            if (result.IsConnected)
            {
                ReplaceModels(result.Models);
            }
            else
            {
                AlertMessage = result.Message;
            }
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch (Exception exception) when (IsProviderFailure(exception))
        {
            var display = plugin.DescribeFailure(exception);
            ConnectionStatus = display;
            AlertMessage = display;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanUseActions))]
    private async Task RefreshAiProviderModelsAsync()
    {
        CancelModelDiscovery();
        IsBusy = true;
        AlertMessage = string.Empty;
        try
        {
            var settings = BuildSettings(enabled: true);
            var models = await plugin.ListModelsAsync(settings, forceRefresh: true, lifetime.Token);
            ReplaceModels(models);
            lastAutoDiscoveryKey = BuildDiscoveryKey(settings);
            ConnectionStatus = models.Count == 0
                ? LocalizationService.Current.Get(HostTextKeys.AiProviderNoModels)
                : LocalizationService.Current.Format(HostTextKeys.AiProviderModelsLoaded, models.Count);
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch (Exception exception) when (IsProviderFailure(exception))
        {
            AlertMessage = plugin.DescribeFailure(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    internal void OnProviderCredentialsCommitted()
    {
        if (!applying)
        {
            StartModelDiscovery(forceRefresh: false, automatic: true);
        }
    }

    internal void OnProviderEndpointCommitted()
    {
        if (!applying)
        {
            StartModelDiscovery(forceRefresh: false, automatic: true);
        }
    }

    private void StartModelDiscovery(bool forceRefresh, bool automatic)
    {
        CancelModelDiscovery();
        modelDiscoveryTask = Task.CompletedTask;
        if (SelectedAiProvider is not { DiscoverModelsDynamically: true })
        {
            lastAutoDiscoveryKey = null;
            return;
        }

        if (string.IsNullOrWhiteSpace(AiProviderApiKey))
        {
            lastAutoDiscoveryKey = null;
            if (automatic)
            {
                ConnectionStatus = LocalizationService.Current.Get(CloudModelsKey + "api_key_required");
            }

            return;
        }

        var settings = BuildSettings(enabled: true);
        var discoveryKey = BuildDiscoveryKey(settings);
        if (automatic && !forceRefresh &&
            string.Equals(discoveryKey, lastAutoDiscoveryKey, StringComparison.Ordinal))
        {
            return;
        }

        lastAutoDiscoveryKey = discoveryKey;
        var version = ++modelDiscoveryVersion;
        var cancellation = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        modelDiscoveryCancellation = cancellation;
        modelDiscoveryTask = DiscoverModelsAsync(settings, forceRefresh, version, cancellation, automatic);
    }

    private async Task DiscoverModelsAsync(AiProviderSettings settings, bool forceRefresh, int version,
        CancellationTokenSource cancellation, bool automatic)
    {
        var cancellationToken = cancellation.Token;
        try
        {
            if (automatic)
            {
                ConnectionStatus = LocalizationService.Current.Get(CloudModelsKey + "loading");
            }

            var models = await plugin.ListModelsAsync(settings, forceRefresh, cancellationToken);
            if (version != modelDiscoveryVersion || cancellationToken.IsCancellationRequested)
            {
                return;
            }

            ReplaceModels(models);
            AlertMessage = string.Empty;
            ConnectionStatus = models.Count == 0
                ? LocalizationService.Current.Get(HostTextKeys.AiProviderNoModels)
                : LocalizationService.Current.Format(HostTextKeys.AiProviderModelsLoaded, models.Count);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested ||
                                                   lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (IsProviderFailure(exception))
        {
            if (version != modelDiscoveryVersion)
            {
                return;
            }

            var display = plugin.DescribeFailure(exception);
            ConnectionStatus = display;
            AlertMessage = display;
        }
    }

    private static string BuildDiscoveryKey(AiProviderSettings settings)
    {
        var keyHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(settings.ApiKey.Trim())));
        return string.Join('\n', settings.ProviderId, settings.Protocol, settings.Address, settings.Port, keyHash);
    }

    private void CancelModelDiscovery()
    {
        modelDiscoveryVersion++;
        var cancellation = modelDiscoveryCancellation;
        modelDiscoveryCancellation = null;
        if (cancellation is null)
        {
            return;
        }

        try
        {
            cancellation.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        cancellation.Dispose();
    }

    [RelayCommand(CanExecute = nameof(AiProviderCanStartServer))]
    private async Task StartAiProviderServerAsync()
    {
        IsBusy = true;
        AlertMessage = string.Empty;
        try
        {
            var error = await plugin.StartServerAsync(BuildSettings(enabled: true), lifetime.Token);
            if (error is null)
            {
                ConnectionStatus = LocalizationService.Current.Get(HostTextKeys.AiProviderServerStarted);
            }
            else
            {
                AlertMessage = error;
            }
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch (Exception exception) when (IsProviderFailure(exception))
        {
            AlertMessage = plugin.DescribeFailure(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(ShowProviderSource))]
    private void OpenProviderSource() => TryOpenLink(ProviderSource);

    [RelayCommand(CanExecute = nameof(CanDetectProvider))]
    private async Task DetectProviderAsync()
    {
        if (!CanDetectProvider || SelectedDefinition is not { } provider)
        {
            return;
        }

        const string message = "plugins.ai.openaicompatible.message.options.provider_detection.";
        var localization = LocalizationService.Current;
        var token = lifetime.Token;
        IsBusy = true;
        AlertMessage = string.Empty;
        ProviderInstallStatus = localization.Format(message + "running", provider.Name);
        try
        {
            var installations = await provider.DetectAsync(plugin.ProviderInstallRoot, token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            ProviderInstallStatus = installations.Count == 0
                ? localization.Format(message + "none", provider.Name)
                : string.Join(Environment.NewLine, installations.Select(installation =>
                {
                    var kind = installation.Kind switch
                    {
                        ProviderInstallationKind.Managed => "managed",
                        ProviderInstallationKind.System => "system",
                        ProviderInstallationKind.DockerContainer => "container",
                        _ => "image"
                    };
                    var found = localization.Format(message + kind, installation.Location);
                    return installation.Configuration is { } configuration
                        ? localization.Format(message + "configuration", found, configuration)
                        : found;
                }));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (OperationCanceledException)
        {
            ProviderInstallStatus = string.Empty;
            AlertMessage = localization.Format(message + "timed_out", provider.Name);
        }
        catch (Exception exception) when (IsProviderFailure(exception) ||
                                         exception is System.ComponentModel.Win32Exception)
        {
            ProviderInstallStatus = string.Empty;
            AlertMessage = localization.Format(message + "failed", provider.Name, plugin.DescribeFailure(exception));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanManageProvider))]
    private Task InstallProviderAsync() => ManageProviderAsync(ProviderOperation.Install);

    [RelayCommand(CanExecute = nameof(CanManageProvider))]
    private Task UpdateProviderAsync() => ManageProviderAsync(ProviderOperation.Update);

    [RelayCommand(CanExecute = nameof(CanManageProvider))]
    private Task UninstallProviderAsync() => ManageProviderAsync(ProviderOperation.Uninstall);

    private async Task ManageProviderAsync(ProviderOperation operation)
    {
        if (SelectedDefinition is not { InstallerName: { } installer } provider || !CanManageProvider)
        {
            return;
        }

        const string message = "plugins.ai.openaicompatible.message.options.provider_installation.";
        var localization = LocalizationService.Current;
        var name = provider.Name;
        IsBusy = true;
        AlertMessage = string.Empty;
        ProviderInstallStatus = localization.Format(message + "running", name, installer);
        var token = lifetime.Token;

        try
        {
            var root = plugin.ProviderInstallRoot;
            var exitCode = await (operation switch
            {
                ProviderOperation.Install => provider.InstallAsync(root, token),
                ProviderOperation.Update => provider.UpdateAsync(root, token),
                _ => provider.UninstallAsync(root, token)
            });
            if (token.IsCancellationRequested)
            {
                return;
            }

            ProviderInstallStatus = string.Empty;
            if (exitCode != 0)
            {
                AlertMessage = localization.Format(message + "exit_code", name, installer, exitCode);
            }
            else if (operation == ProviderOperation.Uninstall)
            {
                ProviderInstallStatus = localization.Format(message + "removed", name);
            }
            else if (installer == "GitHub Releases")
            {
                ProviderInstallStatus = localization.Format(message + "portable_ready", name, Path.Combine(root, provider.Id));
            }
            else
            {
                ProviderInstallStatus = localization.Format(message + "ready", name, installer);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (ProviderInstallerUnavailableException)
        {
            ProviderInstallStatus = string.Empty;
            AlertMessage = localization.Format(message + "installer_missing", installer);
        }
        catch (Exception exception) when (IsProviderFailure(exception) ||
                                         exception is System.ComponentModel.Win32Exception or InvalidDataException)
        {
            ProviderInstallStatus = string.Empty;
            AlertMessage = localization.Format(message + "failed", name, plugin.DescribeFailure(exception));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void NotifyProviderManagementCommands()
    {
        DetectProviderCommand.NotifyCanExecuteChanged();
        InstallProviderCommand.NotifyCanExecuteChanged();
        UpdateProviderCommand.NotifyCanExecuteChanged();
        UninstallProviderCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(ShowApiKeyHelp))]
    private void OpenAiProviderApiKeyHelp() => TryOpenLink(ApiKeyHelpUrl);

    private static bool IsLaunchable(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static void TryOpenLink(string? value)
    {
        if (!IsLaunchable(value))
        {
            return;
        }

        try
        {
            using var process = System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo { FileName = value, UseShellExecute = true });
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            // A missing default browser leaves the link inert; the URL stays visible for copying.
        }
    }

    private static bool IsProviderFailure(Exception exception) => exception is InvalidOperationException
        or IOException or UnauthorizedAccessException or JsonException or ArgumentException
        or NotSupportedException or HttpRequestException or TaskCanceledException or AiProviderException;

    partial void OnSelectedAiProviderChanged(AiProviderChoice? value)
    {
        OnPropertyChanged(nameof(ProviderSource));
        OnPropertyChanged(nameof(ShowProviderSource));
        OnPropertyChanged(nameof(ProviderInstallSource));
        ProviderInstallStatus = string.Empty;
        OpenProviderSourceCommand.NotifyCanExecuteChanged();
        NotifyProviderManagementCommands();
        OnPropertyChanged(nameof(ApiKeyHelpUrl));
        OnPropertyChanged(nameof(ShowApiKeyHelp));
        OpenAiProviderApiKeyHelpCommand.NotifyCanExecuteChanged();
        if (applying || value is null)
        {
            return;
        }

        AiProviderProtocol = value.Protocol;
        AiProviderAddress = value.Address;
        AiProviderPort = value.Port;
        CanStartServer = value.CanStartServer;
        AiProviderModels.Clear();
        if (value.SuggestedModels is { Count: > 0 })
        {
            foreach (var model in value.SuggestedModels)
            {
                AddModel(model);
            }

            AiProviderModel = value.DefaultModel ?? value.SuggestedModels[0];
            AddModel(AiProviderModel);
        }
        else if (value.DefaultModel is not null)
        {
            AiProviderModel = value.DefaultModel;
            AddModel(value.DefaultModel);
        }
        else
        {
            AiProviderModel = string.Empty;
        }

        ConnectionStatus = LocalizationService.Current.Get(HostTextKeys.AiProviderNotChecked);
        AlertMessage = string.Empty;
        UpdateEndpointUrl();
        lastAutoDiscoveryKey = null;
        StartModelDiscovery(forceRefresh: false, automatic: true);
    }

    partial void OnAiProviderProtocolChanged(string value) => UpdateEndpointUrl();

    internal void ValidateAddress() =>
        AddressValidationMessage = AiProviderSettingsValidator.GetAddressError(AiProviderAddress?.Trim() ?? string.Empty);

    partial void OnAiProviderAddressChanged(string value)
    {
        AddressValidationMessage = null;
        UpdateEndpointUrl();
    }

    partial void OnAiProviderPortChanged(int value)
    {
        if (value < 1)
        {
            AiProviderPort = 1;
            return;
        }

        if (value > 65535)
        {
            AiProviderPort = 65535;
            return;
        }

        UpdateEndpointUrl();
    }

    partial void OnAlertMessageChanged(string value) => OnPropertyChanged(nameof(ShowAlert));

    partial void OnCanStartServerChanged(bool value) => OnPropertyChanged(nameof(AiProviderCanStartServer));

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(AiProviderCanStartServer));
        OnPropertyChanged(nameof(CanUseActions));
        NotifyProviderManagementCommands();
        CheckAiProviderConnectionCommand.NotifyCanExecuteChanged();
        RefreshAiProviderModelsCommand.NotifyCanExecuteChanged();
        StartAiProviderServerCommand.NotifyCanExecuteChanged();
    }

    public void Dispose()
    {
        CancelModelDiscovery();
        try { lifetime.Cancel(); }
        catch (Exception exception) when (exception is ObjectDisposedException) { }
        lifetime.Dispose();
    }
}
