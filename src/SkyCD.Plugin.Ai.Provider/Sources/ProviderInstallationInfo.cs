namespace SkyCD.Plugin.Ai.Provider.Sources;

internal sealed record ProviderInstallationInfo(ProviderInstallationKind Kind, string Location, string? Configuration = null);
