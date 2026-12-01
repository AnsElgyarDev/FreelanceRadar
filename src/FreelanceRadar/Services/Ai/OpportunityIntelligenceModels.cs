namespace FreelanceRadar.Services.Ai;

public sealed record OpportunityIntelligenceInput(
    int OpportunityId,
    string Title,
    string Description,
    decimal? BudgetMin,
    decimal? BudgetMax,
    string? Currency,
    string? ExperienceLevel,
    IReadOnlyList<OpportunityIntelligenceSkillInput> Skills,
    OpportunityIntelligenceClientInput? Client,
    OpportunityIntelligenceProfileInput? Profile,
    IReadOnlyList<OpportunityIntelligenceProjectInput> Projects,
    IReadOnlyList<OpportunityIntelligenceTrackInput> Tracks);

public sealed record OpportunityIntelligenceSkillInput(
    int SkillId,
    string Name,
    bool IsRequired,
    string? MinimumLevel);

public sealed record OpportunityIntelligenceClientInput(
    int Id,
    string DisplayName,
    decimal? Rating,
    int? TotalProjectsPosted,
    int? TotalProjectsHired,
    decimal? HiringRate,
    bool? PaymentVerified,
    int? TotalReviews);

public sealed record OpportunityIntelligenceProfileInput(
    string? ExperienceLevel,
    decimal? YearsOfExperience,
    IReadOnlyList<string> SkillNames,
    IReadOnlyList<string> SkillLevels);

public sealed record OpportunityIntelligenceProjectInput(
    string Title,
    string? Role,
    string? Technologies,
    string? Description);

public sealed record OpportunityIntelligenceTrackInput(string Name, string Level);
