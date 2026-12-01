using FreelanceRadar.Dtos;

namespace FreelanceRadar.Dtos;

public enum PriorityLabel
{
    LowPriority,
    ConsiderPriority,
    StrongPriority,
    ExcellentPriority
}

public enum EligibilityStatus
{
    Eligible,
    Ineligible,
    Unknown
}

public enum ApplicationLimitStatus
{
    NotVerified,
    Available,
    LimitReached,
    Unknown
}

public record PrioritizedOpportunityResponse(
    OpportunitySummary Opportunity,
    int Rank,
    int PriorityScore,
    string PriorityLabel,
    int? MatchScore,
    int? OpportunityScore,
    int OpportunityScoreCoverage,
    int? ClientHistoryScore,
    int? BudgetFairnessScore,
    int? ProjectClarityScore,
    string EligibilityStatus,
    string ApplicationLimitStatus,
    int CoveragePercentage,
    List<string> RecommendationReasons,
    List<string> MissingInformation);

public record PriorityExplanationResponse(
    int OpportunityId,
    int Rank,
    int PriorityScore,
    string PriorityLabel,
    string EligibilityStatus,
    string ApplicationLimitStatus,
    int CoveragePercentage,
    List<string> RecommendationReasons,
    List<string> MissingInformation,
    List<PrioritizationFactor> Factors);

public record PrioritizationFactor(
    string Name,
    int Weight,
    int? Score,
    bool IsAvailable,
    string Reason);
