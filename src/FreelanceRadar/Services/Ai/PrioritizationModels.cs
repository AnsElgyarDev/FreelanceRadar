namespace FreelanceRadar.Services.Ai;

public sealed record PrioritizationInput(
    int OpportunityId,
    int? MatchScore,
    int? OpportunityScore,
    int OpportunityCoverage,
    int? ClientHistoryScore,
    int? BudgetFairnessScore,
    int? ProjectClarityScore,
    string EligibilityStatus,
    string ApplicationLimitStatus);

public sealed record PrioritizationResult(
    int OpportunityId,
    int PriorityScore,
    string PriorityLabel,
    int CoveragePercentage,
    IReadOnlyList<PrioritizationFactorResult> Factors,
    IReadOnlyList<string> RecommendationReasons,
    IReadOnlyList<string> MissingInformation,
    string EligibilityStatus,
    string ApplicationLimitStatus);

public sealed record PrioritizationFactorResult(
    string Name,
    int Weight,
    int? Score,
    bool IsAvailable,
    string Reason);
