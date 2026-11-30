namespace FreelanceRadar.Services.Ai;

public interface IAiProvider
{
    Task<AiProviderResult> GenerateAsync(
        AiProviderRequest request,
        CancellationToken cancellationToken);
}
