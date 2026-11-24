namespace FreelanceRadar.Models;

public class FreelancerProfile : IAuditable
{
    public int Id { get; set; }

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string FullName { get; set; } = string.Empty;
    public string? Headline { get; set; }
    public string? Bio { get; set; }
    public string? Country { get; set; }
    public decimal? YearsOfExperience { get; set; }
    public ExperienceLevel? ExperienceLevel { get; set; }

    // Preferences used by the matching/ranking logic
    public decimal? PreferredBudgetMin { get; set; }
    public decimal? PreferredBudgetMax { get; set; }
    public string? PreferredCurrency { get; set; }   // ISO 4217, e.g. "USD"
    public PreferredBudgetType PreferredBudgetType { get; set; } = PreferredBudgetType.Any;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
