using System.IO;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Tests;

/// <summary>
/// Issue #2562: services expose the provider image bytes so consumers can show
/// an identifying icon instead of the neutral glyph.
/// </summary>
public sealed class AiProviderTargetBrandTests
{
    [Theory]
    [InlineData("ollama", true)]
    [InlineData("openai", true)]
    [InlineData("azure-openai", true)]
    [InlineData("custom", false)]
    public void TargetsCarryProviderArtworkBytes(string providerId, bool hasIcon)
    {
        using var workspace = new TestWorkspace();
        var preset = AiProviderCatalog.Find(providerId)!;
        var plugin = new AiProviderPlugin(Path.Combine(workspace.Root, "provider.json"));
        plugin.SaveSettings(new AiProviderSettings
        {
            ProviderId = providerId,
            Protocol = preset.Protocol,
            Address = preset.Address,
            Port = preset.Port,
            Model = "test-model",
            Enabled = true
        });

        var target = Assert.Single(plugin.AvailableAIServiceProviders);

        Assert.Equal(preset.Name + " · test-model", target.Name);
        Assert.Equal(hasIcon, target.Icon.Length > 0);
        if (hasIcon)
            Assert.Equal(new byte[] { 137, 80, 78, 71 }, target.Icon[..4]);

    }
}
