using SkyCD.SDK.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SkyCD.SDK.Localization;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;
using SkyCD.Plugin.Ai.OpenAiCompatible.Sources;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Tests;

public sealed class LoggerInjectionTests
{
    [Fact]
    public async Task ClientUsesTheConstructorLoggerForRequestOutcomes()
    {
        var logger = new RecordingLogger();
        var client = new AiProviderClient(new HttpClient(new StubHandler(HttpStatusCode.OK,
            """{"choices":[{"message":{"content":"ok"}}]}""")), logger);

        await client.AskAsync(Settings(), "holiday.jpg", null, null, CancellationToken.None);

        Assert.Contains("Sending an AI provider request.", logger.Messages);
        Assert.Contains("Received an AI provider response.", logger.Messages);
    }

    [Fact]
    public async Task ClientUsesTheConstructorLoggerForHttpFailures()
    {
        var logger = new RecordingLogger();
        var client = new AiProviderClient(new HttpClient(new StubHandler(HttpStatusCode.InternalServerError,
            """{"error":{"message":"boom"}}""")), logger);

        await Assert.ThrowsAnyAsync<AiProviderException>(() =>
            client.AskAsync(Settings(), "holiday.jpg", null, null, CancellationToken.None));

        Assert.Contains(logger.Messages, message => message.Contains("HTTP 500"));
    }

    [Fact]
    public async Task PluginForwardsTheHostLoggerToTheClient()
    {
        using var workspace = new TestWorkspace();
        var host = new RecordingLogger();
        var plugin = new AiProviderPlugin(Path.Combine(workspace.Root, "provider.json"),
            new HttpClient(new StubHandler(HttpStatusCode.OK, """{"choices":[{"message":{"content":"ok"}}]}""")), host);
        plugin.SaveSettings(new AiProviderSettings { Enabled = true });
        await Assert.Single(plugin.AvailableAIServiceProviders).AskAsync("holiday.jpg");

        Assert.Contains("Sending an AI provider request.", host.Messages);
        Assert.Contains("Received an AI provider response.", host.Messages);
    }

    [Fact]
    public async Task ConnectionFailureIsLocalizedWithItsStatusAndRetainsTheDiagnostic()
    {
        using var workspace = new TestWorkspace();
        var plugin = new AiProviderPlugin(Path.Combine(workspace.Root, "provider.json"),
            new HttpClient(new StubHandler(HttpStatusCode.ServiceUnavailable,
                """{"error":{"message":"provider diagnostic"}}""")), translations: new LithuanianTranslations());

        var outcome = await plugin.CheckConnectionAsync(Settings(), CancellationToken.None);

        Assert.False(outcome.IsConnected);
        Assert.Equal("DI teikėjas grąžino HTTP būsenos kodą 503.", outcome.Message);
        var failure = Assert.IsType<AiProviderHttpFailureException>(outcome.Failure);
        Assert.Contains("provider diagnostic", failure.Message);
    }

    private sealed class LithuanianTranslations : ITranslationService
    {
        public void RegisterCatalog(EmbeddedTranslationCatalog catalog) { }

        public System.Collections.Generic.IReadOnlyList<SkyCD.SDK.Capabilities.AutoTranslation.ConfiguredAutomaticTranslator>
            ConfiguredAutomaticTranslators => [];

        public System.Threading.Tasks.Task<string> DoAutomaticTranslatationAsync(string serviceId, string text,
            string? langFrom, string langTo, System.Threading.CancellationToken cancellationToken = default) =>
            throw new System.NotSupportedException();

        public IReadOnlyDictionary<string, string> GetTranslations() => new Dictionary<string, string>();

        public string Format(string key, params object[] arguments) =>
            key == "errors.http_status" ? $"DI teikėjas grąžino HTTP būsenos kodą {arguments[0]}." : key;
    }

    private static AiProviderSettings Settings() => new()
    {
        Enabled = true,
        ApiKey = "secret",
        Model = "gpt-4o-mini"
    };

    private sealed class RecordingLogger : ILogger
    {
        public List<string> Messages { get; } = [];

        public bool IsEnabled(LogLevel level) => true;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public void Log<TState>(LogLevel level, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(level))
            {
                Messages.Add(formatter(state, exception));
            }
        }
    }

    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
    }
}
