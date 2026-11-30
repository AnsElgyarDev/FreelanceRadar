namespace FreelanceRadar.Services.Ai;

public static class AiProviderUtilities
{
    public static AiProviderResult MapException(Exception exception)
    {
        return exception switch
        {
            TimeoutException => AiProviderResult.Failed(AiProviderFailure.ProviderTimeout),
            TaskCanceledException => AiProviderResult.Failed(AiProviderFailure.ProviderTimeout),
            OperationCanceledException => AiProviderResult.Failed(AiProviderFailure.ProviderTimeout),
            HttpRequestException => AiProviderResult.Failed(AiProviderFailure.ProviderUnavailable),
            _ => AiProviderResult.Failed(AiProviderFailure.InvalidResponse)
        };
    }

    public static AiProviderResult ValidateResponse(string? response, int maxOutputCharacters)
    {
        if (string.IsNullOrWhiteSpace(response))
            return AiProviderResult.Failed(AiProviderFailure.InvalidResponse);
        if (response.Length > maxOutputCharacters)
            return AiProviderResult.Failed(AiProviderFailure.InvalidResponse);

        return AiProviderResult.Success(response);
    }
}
