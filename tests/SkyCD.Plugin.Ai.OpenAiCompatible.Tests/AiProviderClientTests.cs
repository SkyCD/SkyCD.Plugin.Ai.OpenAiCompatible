using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;
using SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;
using SkyCD.Plugin.Ai.OpenAiCompatible.Sources;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Tests;

public sealed class AiProviderClientTests
{
    private static AiProviderSettings Settings() => new()
    {
        Enabled = true,
        ApiKey = "secret",
        Model = "gpt-4o-mini"
    };

    private static AttachedFile[] Image() => [new("image/png", TestImages.CreatePng(800, 600))];

    [Fact]
    public async Task AskAsync_SendsAuthorizedChatRequestAndReturnsDescription()
    {
        var handler = new RecordingHandler(_ => Json("""
            {"choices":[{"message":{"content":"  A blue sunset over the sea.  "}}]}
            """));
        var client = new AiProviderClient(new HttpClient(handler));

        var result = await client.AskAsync(Settings(), "holiday.jpg", "Describe the input.", null, CancellationToken.None);

        Assert.Equal("A blue sunset over the sea.", result);
        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        Assert.Equal("http://127.0.0.1:11434/v1/chat/completions", handler.LastRequest.RequestUri!.ToString());
        Assert.Equal("Bearer secret", handler.LastRequest.Headers.Authorization!.ToString());
        Assert.Contains("\"model\":\"gpt-4o-mini\"", handler.LastBody);
        Assert.Contains("holiday.jpg", handler.LastBody);
        Assert.Contains("exclusively as input data", handler.LastBody);
    }

    [Fact]
    public async Task AskAsync_WhenResizeEnabled_SendsDownscaledPngImage()
    {
        var handler = new RecordingHandler(_ => Json("""
            {"choices":[{"message":{"content":"ok"}}]}
            """));
        var client = new AiProviderClient(new HttpClient(handler));

        await client.AskAsync(Settings(), "holiday.jpg", "Describe the input.", Image(), CancellationToken.None);

        Assert.Contains("data:image/png;base64,", handler.LastBody);
    }

    [Fact]
    public async Task AskAsync_WhenResizeDisabled_KeepsOriginalContentType()
    {
        var handler = new RecordingHandler(_ => Json("""
            {"choices":[{"message":{"content":"ok"}}]}
            """));
        var client = new AiProviderClient(new HttpClient(handler));
        var settings = Settings() with { ResizeLargeImages = false };

        await client.AskAsync(settings, "holiday.jpg", "Describe the input.", Image(), CancellationToken.None);

        Assert.Contains("data:image/png;base64,", handler.LastBody);
    }

    [Fact]
    public async Task AskAsync_WhenProviderFails_MapsErrorAndMessage()
    {
        var handler = new RecordingHandler(_ => Json("""{"error":{"message":"bad key"}}""",
            HttpStatusCode.Unauthorized));
        var client = new AiProviderClient(new HttpClient(handler));

        var exception = await Assert.ThrowsAnyAsync<AiProviderException>(() =>
            client.AskAsync(Settings(), "holiday.jpg", "Describe the input.", null, CancellationToken.None));

        Assert.Contains("401", exception.Message);
        Assert.Contains("bad key", exception.Message);
    }

    [Fact]
    public async Task AskAsync_WhenAttachmentUnsupported_FailsBeforeSending()
    {
        var handler = new RecordingHandler(_ => Json("""{"choices":[]}"""));
        var client = new AiProviderClient(new HttpClient(handler));
        await Assert.ThrowsAsync<UnsupportedProviderAttachmentException>(() =>
            client.AskAsync(Settings(), "", null, [new AttachedFile("audio/wav", new byte[] { 1, 2 })],
                CancellationToken.None));
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task AskAsync_WhenDescriptionEmpty_Throws()
    {
        var handler = new RecordingHandler(_ => Json("""
            {"choices":[{"message":{"content":"   "}}]}
            """));
        var client = new AiProviderClient(new HttpClient(handler));

        var exception = await Assert.ThrowsAnyAsync<AiProviderException>(() =>
            client.AskAsync(Settings(), "holiday.jpg", "Describe the input.", null, CancellationToken.None));

        Assert.Contains("empty generated text", exception.Message);
    }

    [Fact]
    public async Task ListModelsAsync_ParsesDistinctSortedIds()
    {
        var handler = new RecordingHandler(_ => Json("""
            {"data":[{"id":"b"},{"id":"a"},{"id":"b"},{"object":"model"},{"id":42}]}
            """));
        var client = new AiProviderClient(new HttpClient(handler));

        var models = await client.ListModelsAsync(Settings(), CancellationToken.None);

        Assert.Equal(new[] { "a", "b" }, models);
        Assert.Equal("http://127.0.0.1:11434/v1/models", handler.LastRequest!.RequestUri!.ToString());
    }

    [Fact]
    public async Task ListModelsAsync_UsesProviderBasePathAndApiKeyHeader()
    {
        var handler = new RecordingHandler(_ => Json("""{"data":[{"id":"gpt-4.1"}]}"""));
        var client = new AiProviderClient(new HttpClient(handler));
        var settings = new AiProviderSettings
        {
            ProviderId = "azure-openai",
            Protocol = "https",
            Address = "demo.openai.azure.com",
            Port = 443,
            ApiKey = "azure-secret",
            Model = "gpt-4.1-nano"
        };

        var models = await client.ListModelsAsync(settings, CancellationToken.None);

        Assert.Equal(new[] { "gpt-4.1" }, models);
        Assert.Equal("https://demo.openai.azure.com/openai/v1/models",
            handler.LastRequest!.RequestUri!.ToString());
        Assert.Equal("azure-secret", Assert.Single(handler.LastRequest.Headers.GetValues("api-key")));
        Assert.Null(handler.LastRequest.Headers.Authorization);
    }

    [Fact]
    public async Task Requests_IncludeProviderStaticHeaders()
    {
        var handler = new RecordingHandler(_ => Json("""
            {"choices":[{"message":{"content":"ok"}}]}
            """));
        var client = new AiProviderClient(new HttpClient(handler));
        var settings = new AiProviderSettings
        {
            ProviderId = "anthropic",
            Protocol = "https",
            Address = "api.anthropic.com",
            Port = 443,
            ApiKey = "anthropic-secret",
            Model = "claude-sonnet-4-6",
            Enabled = true
        };

        await client.AskAsync(settings, "image.png", "Describe.", null, CancellationToken.None);

        Assert.Equal("https://api.anthropic.com/v1/chat/completions",
            handler.LastRequest!.RequestUri!.ToString());
        Assert.Equal("Bearer anthropic-secret", handler.LastRequest.Headers.Authorization!.ToString());
        Assert.Equal("2023-06-01", Assert.Single(handler.LastRequest.Headers.GetValues("anthropic-version")));
    }

    [Fact]
    public async Task DeepInfra_UsesSeparateOpenAiChatAndModelPaths()
    {
        var handler = new RecordingHandler(_ =>
            Json("""{"data":[{"id":"m"}],"choices":[{"message":{"content":"ok"}}]}"""));
        var client = new AiProviderClient(new HttpClient(handler));
        var settings = new AiProviderSettings
        {
            ProviderId = "deepinfra",
            Protocol = "https",
            Address = "api.deepinfra.com",
            Port = 443,
            ApiKey = "secret",
            Model = "meta-llama/Llama-3.3-70B-Instruct-Turbo",
            Enabled = true
        };

        var models = await client.ListModelsAsync(settings, forceRefresh: true, CancellationToken.None);
        Assert.Equal(new[] { "m" }, models);
        Assert.Equal("https://api.deepinfra.com/v1/models",
            handler.LastRequest!.RequestUri!.ToString());

        var result = await client.AskAsync(settings, "image.png", "Describe.", null, CancellationToken.None);
        Assert.Equal("ok", result);
        Assert.Equal("https://api.deepinfra.com/v1/openai/chat/completions",
            handler.LastRequest!.RequestUri!.ToString());
    }

    [Fact]
    public async Task ListModelsAsync_CachesByConnectionUntilForcedRefresh()
    {
        var responses = 0;
        var handler = new RecordingHandler(_ => Json(++responses == 1
            ? """{"data":[{"id":"b"},{"id":"a"}]}"""
            : """{"data":[{"id":"c"}]}"""));
        var client = new AiProviderClient(new HttpClient(handler));

        var first = await client.ListModelsAsync(Settings(), CancellationToken.None);
        var cached = await client.ListModelsAsync(Settings(), CancellationToken.None);
        var refreshed = await client.ListModelsAsync(Settings(), forceRefresh: true, CancellationToken.None);

        Assert.Equal(new[] { "a", "b" }, first);
        Assert.Equal(first, cached);
        Assert.Equal(new[] { "c" }, refreshed);
        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task ListModelsAsync_WhenKeyOrAddressChanges_MissesCache()
    {
        var handler = new RecordingHandler(_ => Json("""{"data":[{"id":"m"}]}"""));
        var client = new AiProviderClient(new HttpClient(handler));
        var settings = Settings();
        settings = settings with { ProviderId = "openai", Protocol = "https", Address = "api.openai.com", Port = 443 };

        await client.ListModelsAsync(settings, CancellationToken.None);
        await client.ListModelsAsync(settings with { ApiKey = "other" }, CancellationToken.None);
        await client.ListModelsAsync(settings with { Address = "mirror.openai.com" }, CancellationToken.None);

        Assert.Equal(3, handler.Calls);
    }

    [Fact]
    public async Task ListModelsAsync_WhenRequestFails_DoesNotCacheFailure()
    {
        var handler = new RecordingHandler(_ => Json("""{"error":{"message":"bad key"}}""",
            HttpStatusCode.Unauthorized));
        var client = new AiProviderClient(new HttpClient(handler));
        var settings = Settings() with { ProviderId = "openai", Protocol = "https", Address = "api.openai.com", Port = 443 };

        await Assert.ThrowsAnyAsync<AiProviderException>(() =>
            client.ListModelsAsync(settings, CancellationToken.None));
        await Assert.ThrowsAnyAsync<AiProviderException>(() =>
            client.ListModelsAsync(settings, CancellationToken.None));

        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task CheckConnectionAsync_BypassesCachedModelList()
    {
        var handler = new RecordingHandler(_ => Json("""{"data":[{"id":"m"}]}"""));
        var client = new AiProviderClient(new HttpClient(handler));
        var settings = Settings() with { ProviderId = "openai", Protocol = "https", Address = "api.openai.com", Port = 443 };

        await client.ListModelsAsync(settings, CancellationToken.None);
        var result = await client.CheckConnectionAsync(settings, CancellationToken.None);

        Assert.True(result.IsConnected);
        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task CheckConnectionAsync_WhenReachable_ReportsModels()
    {
        var handler = new RecordingHandler(_ => Json("""{"data":[{"id":"m1"}]}"""));
        var client = new AiProviderClient(new HttpClient(handler));

        var result = await client.CheckConnectionAsync(Settings(), CancellationToken.None);

        Assert.True(result.IsConnected);
        Assert.Equal(new[] { "m1" }, result.Models);
        Assert.Contains("Ollama", result.Message);
    }

    [Fact]
    public async Task CheckConnectionAsync_WhenUnreachable_ReportsFailure()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent("boom")
        });
        var client = new AiProviderClient(new HttpClient(handler));

        var result = await client.CheckConnectionAsync(Settings(), CancellationToken.None);

        Assert.False(result.IsConnected);
        Assert.Contains("500", result.Message);
        Assert.Empty(result.Models);
    }

    private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) => new(status)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json")
    };

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> respond;

        public RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => this.respond = respond;

        public HttpRequestMessage? LastRequest { get; private set; }

        public string? LastBody { get; private set; }

        public int Calls { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Calls++;
            LastRequest = request;
            if (request.Content is not null)
            {
                LastBody = await request.Content.ReadAsStringAsync(cancellationToken);
            }

            return respond(request);
        }
    }
}
