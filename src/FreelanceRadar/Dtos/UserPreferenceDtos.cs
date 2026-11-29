namespace FreelanceRadar.Dtos;

public record UpdateUserPreferenceRequest(
    string? Language,
    string? Theme,
    string? PreferredBudgetType,
    bool? NewMatchingOpportunities,
    bool? StrongMatches,
    bool? ApplicationStatusUpdates,
    bool? NewInvitations,
    bool? ImportantPlatformUpdates,
    bool? Reminders);

public record UserPreferenceResponse(
    string Language,
    string Theme,
    string PreferredBudgetType,
    bool NewMatchingOpportunities,
    bool StrongMatches,
    bool ApplicationStatusUpdates,
    bool NewInvitations,
    bool ImportantPlatformUpdates,
    bool Reminders,
    DateTime UpdatedAt);
