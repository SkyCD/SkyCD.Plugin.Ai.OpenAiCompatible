using System;
using System.Linq;
using SkyCD.Plugin.Ai.OpenAiCompatible.Sources;
using SkyCD.Plugin.Ai.OpenAiCompatible.Views;
using Xunit;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Tests;

public sealed class AiProviderCatalogTests
{
    private static readonly string[] LocalProviderIds =
        ["ollama", "colibri", "llamacpp", "koboldcpp", "jan", "localai", "vllm"];

    [Fact]
    public void RegisteredProvidersResolveAsStableInstancesInPickerOrder()
    {
        var definitions = AiProviderCatalog.Providers;
        Assert.Equal(LocalProviderIds, definitions.Take(LocalProviderIds.Length).Select(provider => provider.Id));
        Assert.Equal("openai", definitions[LocalProviderIds.Length].Id);
        Assert.Equal("custom", definitions[^1].Id);
        Assert.All(definitions, choice =>
            Assert.Same(AiProviderCatalog.FindDefinition(choice), AiProviderCatalog.FindDefinition(AiProviderCatalog.Find(choice.Id))));
        Assert.Equal("custom", definitions.Single(provider => provider.Section == AiProviderSection.Others).Id);
        Assert.All(definitions.Where(provider => provider.Section == AiProviderSection.CloudProviders),
            provider => Assert.True(provider.DiscoverModelsDynamically, provider.Id));
        Assert.Equal("ollama", AiProviderCatalog.Default.Id);
    }

    [Fact]
    public void CloudProviders_AreBetweenLocalAndCustomSections()
    {
        var sections = AiProviderCatalog.Providers.Select(provider => provider.Section).ToArray();

        Assert.Equal(AiProviderSection.LocalServers, sections[0]);
        Assert.Equal(AiProviderSection.CloudProviders, sections[LocalProviderIds.Length]);
        Assert.Equal(AiProviderSection.CloudProviders, sections[^2]);
        Assert.Equal(AiProviderSection.Others, sections[^1]);
        Assert.True(AiProviderCatalog.Providers.Count(provider =>
            provider.Section == AiProviderSection.CloudProviders) >= 20);
    }

    [Fact]
    public void CloudProviders_DeclareBasePathAndAuthenticationConventions()
    {
        var openai = AiProviderCatalog.Find("openai")!;
        Assert.Equal("/v1", openai.BasePath);
        Assert.Null(openai.SuggestedModels);
        Assert.Equal("gpt-4.1-mini", openai.DefaultModel);
        Assert.True(openai.DiscoverModelsDynamically);

        var azure = AiProviderCatalog.Find("azure-openai")!;
        Assert.Equal("https", azure.Protocol);
        Assert.Equal(443, azure.Port);
        Assert.Equal("/openai/v1", azure.BasePath);
        Assert.Equal("api-key", azure.ApiKeyHeader);
        Assert.Equal(string.Empty, azure.ApiKeyPrefix);

        var anthropic = AiProviderCatalog.Find("anthropic")!;
        Assert.Equal("2023-06-01", anthropic.Headers!["anthropic-version"]);

        var deepinfra = AiProviderCatalog.Find("deepinfra")!;
        Assert.Equal("/v1/openai", deepinfra.BasePath);
        Assert.Equal("/v1/models", deepinfra.ModelsPath);
    }

    [Fact]
    public void BuildEndpoint_UsesProtocolAddressPortAndVersionPath()
    {
        var settings = new AiProviderSettings
        {
            Protocol = "http",
            Address = "127.0.0.1",
            Port = 11434
        };

        var endpoint = AiProviderCatalog.BuildEndpoint(settings);

        Assert.Equal("http://127.0.0.1:11434/v1", endpoint);
    }

    [Fact]
    public void BuildEndpoint_UsesCloudProviderBasePathAndOptionalModelsPath()
    {
        var azure = new AiProviderSettings
        {
            ProviderId = "azure-openai",
            Protocol = "https",
            Address = "demo.openai.azure.com",
            Port = 443
        };
        Assert.Equal("https://demo.openai.azure.com:443/openai/v1",
            AiProviderCatalog.BuildEndpoint(azure));
        Assert.Equal("https://demo.openai.azure.com:443/openai/v1/models",
            AiProviderCatalog.BuildModelsEndpoint(azure));

        var deepinfra = new AiProviderSettings
        {
            ProviderId = "deepinfra",
            Protocol = "https",
            Address = "api.deepinfra.com",
            Port = 443
        };
        Assert.Equal("https://api.deepinfra.com:443/v1/openai",
            AiProviderCatalog.BuildEndpoint(deepinfra));
        Assert.Equal("https://api.deepinfra.com:443/v1/models",
            AiProviderCatalog.BuildModelsEndpoint(deepinfra));
    }

    [Theory]
    [InlineData("127.0.0.1", true)]
    [InlineData("localhost", true)]
    [InlineData("LOCALHOST", true)]
    [InlineData("::1", true)]
    [InlineData("api.openai.com", false)]
    public void IsLoopback_DetectsLocalHosts(string address, bool expected)
    {
        var settings = new AiProviderSettings { Address = address };

        Assert.Equal(expected, AiProviderCatalog.IsLoopback(settings));
    }

    [Fact]
    public void ServerCommand_IsAllowlistedPerProvider()
    {
        Assert.Equal(("ollama", "serve"), AiProviderCatalog.ServerCommand("ollama"));
        Assert.Null(AiProviderCatalog.ServerCommand("lmstudio"));
        Assert.Equal(("coli", "serve"), AiProviderCatalog.ServerCommand("colibri"));
        Assert.Null(AiProviderCatalog.ServerCommand("llamacpp"));
        Assert.Null(AiProviderCatalog.ServerCommand("custom"));
    }

    [Fact]
    public void Providers_AreLocalServicesOnly()
    {
        var localProviders = AiProviderCatalog.Providers
            .Where(provider => provider.Section == AiProviderSection.LocalServers)
            .ToArray();
        Assert.All(localProviders, provider =>
        {
            Assert.Equal("http", provider.Protocol);
            Assert.True(AiProviderCatalog.IsLoopback(new AiProviderSettings { Address = provider.Address }),
                provider.Id);
        });
        Assert.Contains(localProviders, provider => provider.Id == "colibri");
        Assert.Contains(localProviders, provider => provider.Id == "llamacpp");
        Assert.Contains(localProviders, provider => provider.Id == "ollama");
        Assert.DoesNotContain(localProviders, provider => provider.Id == "lmstudio");
        Assert.DoesNotContain(localProviders, provider => provider.Id == "openai");
    }

    [Fact]
    public void SwitchingProviders_OffersSuggestedModels()
    {
        Assert.NotEmpty(AiProviderCatalog.Find("ollama")!.SuggestedModels!);
        Assert.Equal("llama3.2", AiProviderCatalog.Find("ollama")!.DefaultModel);
        Assert.NotEmpty(AiProviderCatalog.Find("colibri")!.SuggestedModels!);
    }

    [Fact]
    public void EveryPreset_ProvidesOfficialArtworkOrUsesItsMonogram()
    {
        Assert.All(AiProviderCatalog.Providers, provider =>
        {
            Assert.InRange(provider.Monogram.Length, 1, 3);
            Assert.Matches("^[A-Za-z]+$", provider.Monogram);
            if (provider.Section == AiProviderSection.CloudProviders)
            {
                Assert.StartsWith("lobe:", provider.IconKey);
                using var icon = ProviderIconLoader.OpenPng(provider.IconKey, darkTheme: false);
                Assert.NotNull(icon);
                return;
            }

            if (provider.Id is "colibri" or "jan" or "ollama" or "llamacpp" or "vllm")
            {
                Assert.Equal("llm-backend:" + provider.Id, provider.IconKey);
                return;
            }

            Assert.Null(provider.IconKey);
        });
        Assert.Equal("AI", AiProviderCatalog.Find("custom")!.Monogram);
    }

    [Fact]
    public void PresetsWithSuggestedModels_IncludeTheirDefaultModel()
    {
        foreach (var provider in AiProviderCatalog.Providers)
        {
            if (provider.SuggestedModels is { Count: > 0 } suggested)
            {
                Assert.NotNull(provider.DefaultModel);
                Assert.Contains(provider.DefaultModel!, suggested, StringComparer.OrdinalIgnoreCase);
            }
        }

    }

    [Fact]
    public void Find_IsCaseInsensitive()
    {
        Assert.Equal("Ollama", AiProviderCatalog.Find("OLLAMA")?.Name);
        Assert.Null(AiProviderCatalog.Find("missing"));
    }
}
