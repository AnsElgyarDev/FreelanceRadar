using System.Text.Json.Serialization;

namespace FreelanceRadar.Services.Ai;

public sealed class ProposalProviderOutput
{
    [JsonPropertyName("mode")]
    public string Mode { get; set; } = string.Empty;

    [JsonPropertyName("questions")]
    public List<ProposalProviderQuestion> Questions { get; set; } = new();

    [JsonPropertyName("proposals")]
    public List<ProposalProviderVariant> Proposals { get; set; } = new();
}

public sealed class ProposalProviderQuestion
{
    [JsonPropertyName("key")]
    public string Key { get; set; } = string.Empty;

    [JsonPropertyName("question")]
    public string Question { get; set; } = string.Empty;
}

public sealed class ProposalProviderVariant
{
    [JsonPropertyName("style")]
    public string Style { get; set; } = string.Empty;

    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;
}
