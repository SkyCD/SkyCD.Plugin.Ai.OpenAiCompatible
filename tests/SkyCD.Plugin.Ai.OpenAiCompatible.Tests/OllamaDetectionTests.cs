using SkyCD.Plugin.Ai.OpenAiCompatible.Sources.Ollama;
using Xunit;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Tests;

public sealed class OllamaDetectionTests
{
    [Theory]
    [InlineData("127.0.0.1:24555", "http://127.0.0.1:24555")]
    [InlineData("localhost", "http://localhost:11434")]
    [InlineData("localhost:80", "http://localhost:80")]
    [InlineData(":24555", "http://127.0.0.1:24555")]
    [InlineData("::1", "http://[::1]:11434")]
    [InlineData("https://localhost:24555/", "https://localhost:24555")]
    [InlineData("http://user:token@localhost:24555", null)]
    [InlineData("http://localhost:24555/?key=token", null)]
    public void NormalizesHostWithoutExposingCredentials(string value, string? expected) =>
        Assert.Equal(expected, OllamaProvider.NormalizeConfiguredHost(value));
}
