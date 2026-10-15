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
    public string? City { get; set; }
    public string? TimeZone { get; set; }
    public string? PhoneNumber { get; set; }
    public string? AdditionalEmail { get; set; }
    public string? LinkedInUrl { get; set; }
    public string? GitHubUrl { get; set; }
    public string? PortfolioWebsiteUrl { get; set; }
    public decimal? YearsOfExperience { get; set; }
    public ExperienceLevel? ExperienceLevel { get; set; }

    public Availability? Availability { get; set; }
    public WorkType? PreferredWorkType { get; set; }

    public decimal? PreferredBudgetMin { get; set; }
    public decimal? PreferredBudgetMax { get; set; }
    public string? PreferredCurrency { get; set; }
    public PreferredBudgetType PreferredBudgetType { get; set; } = PreferredBudgetType.Any;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}