namespace FreelanceRadar.Dtos;

public record OpportunitySummary(
    int Id,
    string? ExternalOpportunityId,
    int? PlatformId,
    string? PlatformName,
    string? PlatformSlug,
    string Title,
    string? ProjectUrl,
    string BudgetType,
    decimal? BudgetMin,
    decimal? BudgetMax,
    string? Currency,
    string? ExperienceLevel,
    int? CategoryId,
    string? CategoryName,
    int? ClientId,
    string? ClientName,
    DateTime? PublishedAt,
    DateTime CollectedAt,
    DateTime LastUpdatedAt,
    string SourceType,
    string DataStatus,
    bool IsActive);

public record OpportunityDetail(
    int Id,
    string? ExternalOpportunityId,
    int? PlatformId,
    string? PlatformName,
    string? PlatformSlug,
    string Title,
    string Description,
    string? ProjectUrl,
    string BudgetType,
    decimal? BudgetMin,
    decimal? BudgetMax,
    string? Currency,
    string? ExperienceLevel,
    int? CategoryId,
    string? CategoryName,
    int? ClientId,
    string? ClientName,
    string? ClientProfileUrl,
    DateTime? PublishedAt,
    DateTime CollectedAt,
    DateTime LastUpdatedAt,
    string SourceType,
    string DataStatus,
    bool IsActive,
    List<OpportunitySkillResponse> Skills);

public record OpportunitySkillResponse(
    int SkillId,
    string Name,
    bool IsRequired,
    string? MinimumLevel);

public record OpportunitySourceResponse(
    string SourceType,
    bool IsOfficialPlatformData,
    DateTime CollectedAt,
    DateTime LastUpdatedAt,
    string DataStatus);

public record OpportunityStats(
    int TotalActive,
    int PublishedLast7Days,
    List<OpportunityPlatformCount> ByPlatform,
    List<OpportunityCategoryCount> ByCategory);

public record OpportunityPlatformCount(int? PlatformId, string Name, int Count);

public record OpportunityCategoryCount(int? CategoryId, string Name, int Count);
