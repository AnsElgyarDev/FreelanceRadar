namespace FreelanceRadar.Models;

public class Application : IAuditable
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public int? OpportunityId { get; set; }
    public Opportunity? Opportunity { get; set; }
    public int? PlatformId { get; set; }
    public Platform? Platform { get; set; }
    public string ProjectTitleSnapshot { get; set; } = string.Empty;
    public string? ProjectDescriptionSnapshot { get; set; }
    public string? ProjectUrl { get; set; }
    public decimal? BudgetMinSnapshot { get; set; }
    public decimal? BudgetMaxSnapshot { get; set; }
    public string? CurrencySnapshot { get; set; }
    public OpportunityBudgetType? BudgetTypeSnapshot { get; set; }
    public DateTime ApplicationDate { get; set; } = DateTime.UtcNow;
    public string? SubmittedProposalSnapshot { get; set; }
    public ApplicationStatus Status { get; set; } = ApplicationStatus.UnderReview;
    public ApplicationSourceType SourceType { get; set; }
    public ApplicationStatusSource StatusSource { get; set; } = ApplicationStatusSource.Manual;
    public DateTime LastStatusUpdateAt { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
