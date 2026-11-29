namespace FreelanceRadar.Models;

public class Opportunity : IAuditable
{
    public int Id { get; set; }
    public string? ExternalOpportunityId { get; set; }
    public int? PlatformId { get; set; }
    public Platform? Platform { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ProjectUrl { get; set; }
    public OpportunityBudgetType BudgetType { get; set; } = OpportunityBudgetType.Fixed;
    public decimal? BudgetMin { get; set; }
    public decimal? BudgetMax { get; set; }
    public string? Currency { get; set; }
    public ExperienceLevel? ExperienceLevel { get; set; }
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }
    public int? ClientId { get; set; }
    public Client? Client { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CollectedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;
    public OpportunitySourceType SourceType { get; set; } = OpportunitySourceType.Demo;
    public OpportunityDataStatus DataStatus { get; set; } = OpportunityDataStatus.Available;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<OpportunitySkill> OpportunitySkills { get; set; } = new List<OpportunitySkill>();
    public ICollection<SavedOpportunity> SavedByUsers { get; set; } = new List<SavedOpportunity>();
}
