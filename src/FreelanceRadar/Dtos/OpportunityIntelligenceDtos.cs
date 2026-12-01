namespace FreelanceRadar.Dtos;

public record OpportunityIntelligenceFactor(
    string Name,
    int Weight,
    int? Score,
    bool IsAvailable,
    string Reason);

public record OpportunityIntelligenceResponse(
    int OpportunityId,
    int Score,
    string Rating,
    bool IsComplete,
    int CoveragePercentage,
    List<OpportunityIntelligenceFactor> Factors,
    List<string> MissingFactors,
    string Summary,
    string AiStatus,
    DateTime CalculatedAt);

public record OpportunityFactorBreakdownResponse(
    int OpportunityId,
    int CoveragePercentage,
    bool IsComplete,
    List<OpportunityIntelligenceFactor> Factors,
    List<string> MissingFactors);

public record ClientIntelligenceResponse(
    int OpportunityId,
    int? ClientId,
    string? DisplayName,
    decimal? Rating,
    int? TotalProjectsPosted,
    int? TotalProjectsHired,
    decimal? HiringRate,
    bool? PaymentVerified,
    int? TotalReviews,
    List<OpportunityIntelligenceFactor> Factors,
    string Summary);
