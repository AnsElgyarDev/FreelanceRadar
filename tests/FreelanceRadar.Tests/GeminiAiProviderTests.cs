using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using FreelanceRadar.Services.Ai;

namespace FreelanceRadar.Tests;

public class GeminiAiProviderTests
{
    [Fact]
    public async Task GenerateAsync_SendsGeminiRequestAndReturnsText()
    {
        HttpRequestMessage? captured = null;
        string? capturedBody = null;
        var client = new HttpClient(new FakeHttpMessageHandler(async (request, cancellationToken) =>
        {
            captured = request;
            capturedBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return JsonResponse(HttpStatusCode.OK,
                """{"candidates":[{"content":{"parts":[{"text":"Gemini "},{"text":"reply"}]}}]}""");
        }));
        var provider = CreateProvider(client);

        var result = await provider.GenerateAsync(new AiProviderRequest("prompt", 50), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Gemini reply", result.Content);
        Assert.Equal(HttpMethod.Post, captured!.Method);
        Assert.Equal(
            "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent",
            captured.RequestUri!.ToString());
        Assert.DoesNotContain("test-secret", captured.RequestUri.ToString());
        Assert.Equal("test-secret", captured.Headers.GetValues("x-goog-api-key").Single());
        using var body = JsonDocument.Parse(capturedBody!);
        Assert.Equal("prompt", body.RootElement.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString());
        Assert.Equal(2048, body.RootElement.GetProperty("generationConfig").GetProperty("maxOutputTokens").GetInt32());
    }

    [Fact]
    public async Task GenerateAsync_WhenDisabled_ReturnsNotConfiguredWithoutSending()
    {
        var sent = false;
        var provider = CreateProvider(new HttpClient(new FakeHttpMessageHandler((_, _) =>
        {
            sent = true;
            return Task.FromResult(JsonResponse(HttpStatusCode.OK, "{}"));
        })), enabled: false);

        var result = await provider.GenerateAsync(new AiProviderRequest("prompt"), CancellationToken.None);

        Assert.Equal(AiProviderFailure.NotConfigured, result.Failure);
        Assert.False(sent);
    }

    [Fact]
    public async Task GenerateAsync_WhenPromptExceedsInputLimit_ReturnsProviderRejectedRequest()
    {
        var provider = CreateProvider(new HttpClient(new FakeHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(HttpStatusCode.OK, "{}")))), maxInputCharacters: 3);

        var result = await provider.GenerateAsync(new AiProviderRequest("long"), CancellationToken.None);

        Assert.Equal(AiProviderFailure.ProviderRejectedRequest, result.Failure);
    }

    [Theory]
    [InlineData("not-json")]
    [InlineData("""{"candidates":[]}""")]
    [InlineData("""{"candidates":[{"content":{"parts":[{"text":" "}]}}]}""")]
    public async Task GenerateAsync_WhenResponseHasNoUsableText_ReturnsInvalidResponse(string responseBody)
    {
        var provider = CreateProvider(new HttpClient(new FakeHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(HttpStatusCode.OK, responseBody)))));

        var result = await provider.GenerateAsync(new AiProviderRequest("prompt"), CancellationToken.None);

        Assert.Equal(AiProviderFailure.InvalidResponse, result.Failure);
    }

    [Fact]
    public async Task GenerateAsync_WhenResponseExceedsCharacterLimit_ReturnsInvalidResponse()
    {
        var provider = CreateProvider(new HttpClient(new FakeHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(HttpStatusCode.OK,
                """{"candidates":[{"content":{"parts":[{"text":"too long"}]}}]}""")))),
            maxOutputCharacters: 4);

        var result = await provider.GenerateAsync(new AiProviderRequest("prompt"), CancellationToken.None);

        Assert.Equal(AiProviderFailure.InvalidResponse, result.Failure);
    }

    [Fact]
    public async Task GenerateAsync_EnforcesRequestOutputCharacterLimit()
    {
        var provider = CreateProvider(new HttpClient(new FakeHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(HttpStatusCode.OK,
                """{"candidates":[{"content":{"parts":[{"text":"long"}]}}]}""")))));

        var result = await provider.GenerateAsync(new AiProviderRequest("prompt", 3), CancellationToken.None);

        Assert.Equal(AiProviderFailure.InvalidResponse, result.Failure);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "rate limit", AiProviderFailure.RateLimited)]
    [InlineData(HttpStatusCode.TooManyRequests, "quota exhausted", AiProviderFailure.TokenOrUsageLimit)]
    [InlineData(HttpStatusCode.BadRequest, "invalid request", AiProviderFailure.ProviderRejectedRequest)]
    [InlineData(HttpStatusCode.InternalServerError, "upstream failure", AiProviderFailure.ProviderUnavailable)]
    public async Task GenerateAsync_MapsProviderStatus(
        HttpStatusCode statusCode,
        string errorMessage,
        AiProviderFailure expected)
    {
        var provider = CreateProvider(new HttpClient(new FakeHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(statusCode,
                JsonSerializer.Serialize(new { error = new { message = errorMessage } }))))),
            maxRetries: 0);

        var result = await provider.GenerateAsync(new AiProviderRequest("prompt"), CancellationToken.None);

        Assert.Equal(expected, result.Failure);
    }

    [Fact]
    public async Task GenerateAsync_WhenTransportTimesOut_ReturnsProviderTimeout()
    {
        var provider = CreateProvider(new HttpClient(new FakeHttpMessageHandler((_, _) =>
            throw new TaskCanceledException())));

        var result = await provider.GenerateAsync(new AiProviderRequest("prompt"), CancellationToken.None);

        Assert.Equal(AiProviderFailure.ProviderTimeout, result.Failure);
    }

    [Fact]
    public async Task GenerateAsync_WhenNetworkFails_ReturnsProviderUnavailable()
    {
        var provider = CreateProvider(new HttpClient(new FakeHttpMessageHandler((_, _) =>
            throw new HttpRequestException())));

        var result = await provider.GenerateAsync(new AiProviderRequest("prompt"), CancellationToken.None);

        Assert.Equal(AiProviderFailure.ProviderUnavailable, result.Failure);
    }

    [Fact]
    public async Task GenerateAsync_WhenCallerCancels_PropagatesCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var provider = CreateProvider(new HttpClient(new FakeHttpMessageHandler((_, token) =>
            Task.FromCanceled<HttpResponseMessage>(token))));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            provider.GenerateAsync(new AiProviderRequest("prompt"), cancellation.Token));
    }

    private static GeminiAiProvider CreateProvider(
        HttpClient client,
        bool enabled = true,
        int maxInputCharacters = 10_000,
        int maxOutputCharacters = 4_000,
        int maxRetries = 1) =>
        new(client, Options.Create(new AiProviderOptions
        {
            Enabled = enabled,
            Endpoint = "https://generativelanguage.googleapis.com/v1beta",
            ApiKey = "test-secret",
            Model = "gemini-3.5-flash-lite",
            MaxInputCharacters = maxInputCharacters,
            MaxOutputCharacters = maxOutputCharacters,
            MaxOutputTokens = 2048,
            MaxRetries = maxRetries
        }));

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string content) =>
        new(statusCode)
        {
            Content = new StringContent(content, Encoding.UTF8, "application/json")
        };

    private sealed class FakeHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            send(request, cancellationToken);
    }
}
