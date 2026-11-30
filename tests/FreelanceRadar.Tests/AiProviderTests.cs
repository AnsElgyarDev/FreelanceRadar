using Microsoft.Extensions.Options;
using FreelanceRadar.Services.Ai;

namespace FreelanceRadar.Tests;

public class AiProviderTests
{
    [Fact]
    public async Task GenerateAsync_WhenNotConfigured_ReturnsNotConfigured()
    {
        var provider = new UnavailableAiProvider(Options.Create(new AiProviderOptions
        {
            Enabled = false
        }));

        var result = await provider.GenerateAsync(new AiProviderRequest("test"), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(AiProviderFailure.NotConfigured, result.Failure);
    }

    [Fact]
    public void MapException_WhenTimeout_ReturnsProviderTimeout()
    {
        var result = AiProviderUtilities.MapException(new TimeoutException());

        Assert.False(result.IsSuccess);
        Assert.Equal(AiProviderFailure.ProviderTimeout, result.Failure);
    }

    [Fact]
    public void ValidateResponse_WhenInvalid_ReturnsInvalidResponse()
    {
        var result = AiProviderUtilities.ValidateResponse(" ", 4_000);

        Assert.False(result.IsSuccess);
        Assert.Equal(AiProviderFailure.InvalidResponse, result.Failure);
    }
}
