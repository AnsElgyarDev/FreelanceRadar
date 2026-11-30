using Microsoft.Extensions.Options;

namespace FreelanceRadar.Services.Ai;

public sealed class UnavailableAiProvider : IAiProvider
{
    private readonly AiProviderOptions _options;

    public UnavailableAiProvider(IOptions<AiProviderOptions> options)
    {
        _options = options.Value;
    }

    public Task<AiProviderResult> GenerateAsync(
        AiProviderRequest request,
        CancellationToken cancellationToken)
    {
        if (!_options.Enabled ||
            string.IsNullOrWhiteSpace(_options.Endpoint) ||
            string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            return Task.FromResult(AiProviderResult.Failed(AiProviderFailure.NotConfigured));
        }

        return Task.FromResult(AiProviderResult.Failed(AiProviderFailure.ProviderUnavailable));
    }
}
