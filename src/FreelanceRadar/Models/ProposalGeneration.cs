namespace FreelanceRadar.Models;

public enum ProposalGenerationStatus
{
    AwaitingAnswers,
    AwaitingApproval,
    Completed,
    Failed
}

public class ProposalGeneration : IAuditable
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public int? OpportunityId { get; set; }
    public Opportunity? Opportunity { get; set; }
    public string? AdditionalInstructions { get; set; }
    public string? QuestionsJson { get; set; }
    public string? AnswersJson { get; set; }
    public bool AnswersApproved { get; set; }
    public ProposalGenerationStatus Status { get; set; } = ProposalGenerationStatus.AwaitingAnswers;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
