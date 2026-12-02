using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace FreelanceRadar.Services.Ai;

public sealed class GeminiAiProvider : IAiProvider
{
    private readonly HttpClient _httpClient;
    private readonly AiProviderOptions _options;

    public GeminiAiProvider(HttpClient httpClient, IOptions<AiProviderOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<AiProviderResult> GenerateAsync(
        AiProviderRequest request,
        CancellationToken cancellationToken)
    {
        if (!_options.Enabled ||
            string.IsNullOrWhiteSpace(_options.Endpoint) ||
            string.IsNullOrWhiteSpace(_options.ApiKey) ||
            string.IsNullOrWhiteSpace(_options.Model))
        {
            return AiProviderResult.Failed(AiProviderFailure.NotConfigured);
        }

        if (string.IsNullOrWhiteSpace(request.Prompt) ||
            request.Prompt.Length > _options.MaxInputCharacters)
        {
            return AiProviderResult.Failed(AiProviderFailure.ProviderRejectedRequest);
        }

        var maxOutputCharacters = Math.Min(
            _options.MaxOutputCharacters,
            request.MaxOutputCharacters ?? _options.MaxOutputCharacters);
        var endpoint = _options.Endpoint.TrimEnd('/');
        var model = Uri.EscapeDataString(_options.Model);
        var uri = new Uri($"{endpoint}/models/{model}:generateContent", UriKind.Absolute);
        var payload = new GeminiGenerateContentRequest(
            new[] { new GeminiContent(new[] { new GeminiPart(request.Prompt) }) },
            new GeminiGenerationConfig(_options.MaxOutputTokens));

        for (var attempt = 0; ; attempt++)
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, uri);
            message.Headers.TryAddWithoutValidation("x-goog-api-key", _options.ApiKey);
            message.Content = JsonContent.Create(payload);

            HttpResponseMessage response;
            try
            {
                response = await _httpClient.SendAsync(message, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException)
            {
                return AiProviderResult.Failed(AiProviderFailure.ProviderTimeout);
            }
            catch (HttpRequestException) when (attempt < _options.MaxRetries)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(100 * (attempt + 1)), cancellationToken);
                continue;
            }
            catch (HttpRequestException)
            {
                return AiProviderResult.Failed(AiProviderFailure.ProviderUnavailable);
            }

            using (response)
            {
                if ((int)response.StatusCode >= 500 && attempt < _options.MaxRetries)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(100 * (attempt + 1)), cancellationToken);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    var error = await ReadProviderErrorAsync(response, cancellationToken);
                    return AiProviderResult.Failed(MapStatus(response.StatusCode, error));
                }

                try
                {
                    await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                    using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
                    var text = ReadCandidateText(document.RootElement);
                    if (string.IsNullOrWhiteSpace(text) || text.Length > maxOutputCharacters)
                        return AiProviderResult.Failed(AiProviderFailure.InvalidResponse);

                    return AiProviderResult.Success(text);
                }
                catch (JsonException)
                {
                    return AiProviderResult.Failed(AiProviderFailure.InvalidResponse);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (OperationCanceledException)
                {
                    return AiProviderResult.Failed(AiProviderFailure.ProviderTimeout);
                }
                catch (HttpRequestException)
                {
                    return AiProviderResult.Failed(AiProviderFailure.ProviderUnavailable);
                }
                catch (IOException)
                {
                    return AiProviderResult.Failed(AiProviderFailure.ProviderUnavailable);
                }
            }
        }
    }

    private static string? ReadCandidateText(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("candidates", out var candidates) ||
            candidates.ValueKind != JsonValueKind.Array ||
            candidates.GetArrayLength() == 0)
        {
            return null;
        }

        var candidate = candidates[0];
        if (candidate.ValueKind != JsonValueKind.Object ||
            !candidate.TryGetProperty("content", out var content) ||
            content.ValueKind != JsonValueKind.Object ||
            !content.TryGetProperty("parts", out var parts) ||
            parts.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var textParts = parts
            .EnumerateArray()
            .Where(part => part.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
            .Select(part => part.GetProperty("text").GetString())
            .Where(text => !string.IsNullOrEmpty(text));

        return string.Concat(textParts);
    }

    private static async Task<string?> ReadProviderErrorAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            if (document.RootElement.TryGetProperty("error", out var error))
            {
                var message = error.TryGetProperty("message", out var messageElement)
                    ? messageElement.GetString()
                    : null;
                var status = error.TryGetProperty("status", out var statusElement)
                    ? statusElement.GetString()
                    : null;
                return $"{status} {message}";
            }
        }
        catch (JsonException)
        {
            return null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }

        return null;
    }

    private static AiProviderFailure MapStatus(HttpStatusCode statusCode, string? error)
    {
        if (error?.Contains("quota", StringComparison.OrdinalIgnoreCase) == true ||
            error?.Contains("token", StringComparison.OrdinalIgnoreCase) == true ||
            error?.Contains("usage limit", StringComparison.OrdinalIgnoreCase) == true)
        {
            return AiProviderFailure.TokenOrUsageLimit;
        }

        if ((int)statusCode == 429)
            return AiProviderFailure.RateLimited;

        if (statusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.GatewayTimeout)
            return AiProviderFailure.ProviderTimeout;

        if ((int)statusCode >= 500)
            return AiProviderFailure.ProviderUnavailable;

        return AiProviderFailure.ProviderRejectedRequest;
    }

    private sealed record GeminiGenerateContentRequest(
        GeminiContent[] Contents,
        GeminiGenerationConfig GenerationConfig);

    private sealed record GeminiContent(GeminiPart[] Parts);

    private sealed record GeminiPart(string Text);

    private sealed record GeminiGenerationConfig(int MaxOutputTokens);
}
