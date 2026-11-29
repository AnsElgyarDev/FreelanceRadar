namespace FreelanceRadar.Models;

public class MatchResult
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public int OpportunityId { get; set; }
    public int Score { get; set; }
    public string AnalysisJson { get; set; } = string.Empty;
    public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;
}
