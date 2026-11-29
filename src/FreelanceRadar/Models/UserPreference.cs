namespace FreelanceRadar.Models;

public class UserPreference
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public PreferenceLanguage Language { get; set; } = PreferenceLanguage.English;
    public PreferenceTheme Theme { get; set; } = PreferenceTheme.System;
    public PreferredBudgetType PreferredBudgetType { get; set; } = PreferredBudgetType.Any;
    public bool NewMatchingOpportunities { get; set; } = true;
    public bool StrongMatches { get; set; } = true;
    public bool ApplicationStatusUpdates { get; set; } = true;
    public bool NewInvitations { get; set; } = true;
    public bool ImportantPlatformUpdates { get; set; } = true;
    public bool Reminders { get; set; } = true;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
