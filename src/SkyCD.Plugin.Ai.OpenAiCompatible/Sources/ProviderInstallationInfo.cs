namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources;

internal sealed record ProviderInstallationInfo(ProviderInstallationKind Kind, string Location, string? Configuration = null);
