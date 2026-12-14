using System.IO;
using SkyCD.Plugin.Ai.Provider.Models;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Plugin.Ai.Provider.Tests;

/// <summary>
/// Issue #2562: text targets advertise the provider artwork key so consumers can show
/// an identifying icon instead of the neutral glyph.
/// </summary>
public sealed class AiProviderTargetBrandTests
{
    [Theory]
    [InlineData("ollama", "llm-backend:ollama")]
    [InlineData("custom", null)]
    public void TargetsCarryProviderArtworkKey(string providerId, string? brand)
    {
        using var workspace = new TestWorkspace();
        var preset = AiProviderCatalog.Find(providerId)!;
        var plugin = new AiProviderPlugin(Path.Combine(workspace.Root, "provider.json"));
        plugin.SaveSettings(new AiProviderSettings
        {
            ProviderId = providerId,
            Protocol = "http",
            Address = preset.Address,
            Port = preset.Port,
            Model = "test-model",
            Enabled = true
        });

        var target = Assert.Single(plugin.AvailableAIServiceProviders);

        Assert.Equal(preset.Name + " · test-model", target.Name);
        Assert.Equal(brand, target.Icon?.ArtworkKey);
        Assert.Null(target.Icon?.MonochromePaths);

    }
}
