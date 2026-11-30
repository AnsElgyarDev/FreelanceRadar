namespace FreelanceRadar.Services.Ai;

public sealed record AiProviderRequest(string Prompt, int? MaxOutputCharacters = null);

public enum AiProviderFailure
{
    NotConfigured,
    ProviderUnavailable,
    ProviderTimeout,
    RateLimited,
    TokenOrUsageLimit,
    InvalidResponse,
    ProviderRejectedRequest
}

public sealed record AiProviderResult(
    bool IsSuccess,
    string? Content,
    AiProviderFailure? Failure)
{
    public static AiProviderResult Success(string content) =>
        new(true, content, null);

    public static AiProviderResult Failed(AiProviderFailure failure) =>
        new(false, null, failure);
}
