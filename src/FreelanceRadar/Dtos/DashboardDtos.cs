namespace FreelanceRadar.Dtos;

public record DashboardResponse(
    DashboardUser User,
    DashboardInsights Insights,
    List<DashboardRecommendedOpportunity> RecommendedOpportunities,
    int SavedOpportunitiesCount,
    ApplicationStats ApplicationSummary,
    UserPreferenceResponse? Preferences);

public record DashboardUser(
    string? FirstName,
    string? LastName,
    string? ProfilePhotoUrl,
    int ProfileCompletionPercentage);

public record DashboardInsights(int NewOpportunitiesCount, int StrongMatchesCount);

public record DashboardRecommendedOpportunity(
    int OpportunityId,
    string Title,
    string? PlatformName,
    string? CategoryName,
    string BudgetType,
    decimal? BudgetMin,
    decimal? BudgetMax,
    string? Currency,
    int MatchScore,
    DateTime? PublishedAt);
