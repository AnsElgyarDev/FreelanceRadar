namespace FreelanceRadar.Dtos;

// Enums travel as strings ("Senior"); dates as "yyyy-MM-dd".

public record UpsertProfileRequest(
    string? FullName,
    string? Headline,
    string? Bio,
    string? Country,
    decimal? YearsOfExperience,
    string? ExperienceLevel,        // Junior | Mid | Senior | Expert
    decimal? PreferredBudgetMin,
    decimal? PreferredBudgetMax,
    string? PreferredCurrency,      // ISO 4217,  USD
    string? PreferredBudgetType);   // Any | Fixed | Hourly (default Any)

public record SetCategoriesRequest(List<int>? CategoryIds);

public record SkillInput(int SkillId, string? Level, decimal? YearsOfExperience);   // Level: Beginner | Intermediate | Advanced | Expert

public record SetSkillsRequest(List<SkillInput>? Skills);

public record ExperienceRequest(string? Title, string? Company, DateOnly? StartDate, DateOnly? EndDate, string? Description);

public record PortfolioRequest(string? Title, string? Description, string? ProjectUrl, string? ImageUrl, DateOnly? CompletedAt);

// ===================== Responses =====================

public record CategoryResponse(int Id, string Name, string Slug);

public record SkillSummary(int Id, string Name);

public record SkillResponse(int Id, string Name, List<CategoryResponse> Categories);

public record CatalogGroup(CategoryResponse Category, List<SkillSummary> Skills);

public record ProfileSkillResponse(int SkillId, string Name, string? Level, decimal? YearsOfExperience);

public record ProfileSectionsResponse(bool PersonalInfo, bool SkillsOrCv, bool Experience, bool Portfolio, bool WorkPreferences);

public record ExperienceResponse(int Id, string Title, string? Company, DateOnly StartDate, DateOnly? EndDate, string? Description);

public record PortfolioResponse(int Id, string Title, string? Description, string? ProjectUrl, string? ImageUrl, DateOnly? CompletedAt);

public record ProfileResponse(
    int Id,
    string FullName,
    string? Headline,
    string? Bio,
    string? Country,
    decimal? YearsOfExperience,
    string? ExperienceLevel,
    decimal? PreferredBudgetMin,
    decimal? PreferredBudgetMax,
    string? PreferredCurrency,
    string PreferredBudgetType,
    List<CategoryResponse> Categories,
    List<ProfileSkillResponse> Skills,
    List<ExperienceResponse> Experiences,
    List<PortfolioResponse> Portfolios,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    int ProfileCompletionPercentage,
    bool IsProfileCompleted,
    ProfileSectionsResponse CompletionSections
);
