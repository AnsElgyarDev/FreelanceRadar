namespace FreelanceRadar.Services.Ai;

public sealed class AiProviderOptions
{
    public const string SectionName = "AiProvider";

    public bool Enabled { get; set; }
    public string? Endpoint { get; set; }
    public string? ApiKey { get; set; }
    public string? Model { get; set; }
    public int TimeoutSeconds { get; set; } = 30;
    public int MaxInputCharacters { get; set; } = 10_000;
    public int MaxOutputCharacters { get; set; } = 4_000;
    public int MaxOutputTokens { get; set; } = 2_048;
    public int MaxRetries { get; set; }
    public int MaxRequestsPerMinute { get; set; } = 20;
}
