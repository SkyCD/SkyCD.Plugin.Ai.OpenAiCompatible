using System.Collections.Generic;
using System.IO;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Tests;

public sealed class ProviderConfigurationMatrixTests
{
    public static IEnumerable<object[]> Configurations()
    {
        foreach (var preset in AiProviderCatalog.Providers)
            foreach (var protocol in new[] { "http", "https" })
                foreach (var enabled in new[] { false, true })
                    foreach (var resize in new[] { false, true })
                        foreach (var key in new[] { "", "test-key" })
                            yield return new object[] { preset.Id, protocol, enabled, resize, key };
    }

    [Theory]
    [MemberData(nameof(Configurations))]
    public void SavedSettingsDriveThePlan(string providerId, string protocol, bool enabled, bool resize, string key)
    {
        using var workspace = new TestWorkspace();
        var preset = AiProviderCatalog.Find(providerId)!;
        var path = Path.Combine(workspace.Root, "provider.json");
        var settings = new AiProviderSettings
        {
            ProviderId = providerId,
            Protocol = protocol,
            Address = preset.Address,
            Port = preset.Port,
            Model = preset.DefaultModel ?? "user-selected-model",
            ApiKey = key,
            Enabled = enabled,
            ResizeLargeImages = resize,
        };

        var plugin = new AiProviderPlugin(path);
        plugin.SaveSettings(settings);

        Assert.Equal(settings, new AiProviderSettingsStore(path).Read());
        var services = plugin.AvailableAIServiceProviders;
        Assert.Equal(enabled ? 1 : 0, services.Count);
        if (enabled)
            Assert.Equal(settings.Model, services[0].Model);
    }
}
