namespace FreelanceRadar.Dtos;

// Enums travel as strings ("Senior"); dates as "yyyy-MM-dd".

public record UpsertProfileRequest(
    string? FullName,
    string? Headline,
    string? Bio,
    string? Country,
    string? City,
    string? TimeZone,
    string? PhoneNumber,
    string? AdditionalEmail,
    string? LinkedInUrl,
    string? GitHubUrl,
    string? PortfolioWebsiteUrl,
    decimal? YearsOfExperience,
    string? ExperienceLevel,
    string? Availability,
    string? PreferredWorkType,
    decimal? PreferredBudgetMin,
    decimal? PreferredBudgetMax,
    string? PreferredCurrency,
    string? PreferredBudgetType);

public record SetCategoriesRequest(List<int>? CategoryIds);

public record SkillInput(int SkillId, string? Level, decimal? YearsOfExperience);

public record SetSkillsRequest(List<SkillInput>? Skills);

public record ExperienceRequest(string? JobTitle, string? CompanyOrClient, DateOnly? StartDate, DateOnly? EndDate, string? Description);

public record PortfolioRequest(string? ProjectName, string? Description, string? Role, string? Technologies, string? ProjectUrl, string? ImageUrl, DateOnly? CompletedAt);

// ===================== Responses =====================

public record CategoryResponse(int Id, string Name, string Slug);

public record SkillSummary(int Id, string Name);

public record SkillResponse(int Id, string Name, List<CategoryResponse> Categories);

public record CatalogGroup(CategoryResponse Category, List<SkillSummary> Skills);

public record ProfileSkillResponse(int SkillId, string Name, string? Level, decimal? YearsOfExperience);

public record ProfileSectionsResponse(bool PersonalInfo, bool SkillsOrCv, bool Experience, bool Portfolio, bool WorkPreferences, bool EducationOrCertifications);

public record ExperienceResponse(int Id, string JobTitle, string? CompanyOrClient, DateOnly StartDate, DateOnly? EndDate, string? Description);

public record PortfolioResponse(int Id, string ProjectName, string? Description, string? Role, string? Technologies, string? ProjectUrl, string? ImageUrl, DateOnly? CompletedAt, DateTime CreatedAt, DateTime UpdatedAt);

public record PortfolioPageResponse(
    List<PortfolioResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    bool HasNextPage,
    bool HasPreviousPage);

public record ProfileResponse(
    int Id,
    string FullName,
    string? Headline,
    string? Bio,
    string? Country,
    string? City,
    string? TimeZone,
    string? PhoneNumber,
    string? AdditionalEmail,
    string? LinkedInUrl,
    string? GitHubUrl,
    string? PortfolioWebsiteUrl,
    string? ProfilePhotoUrl,
    decimal? YearsOfExperience,
    string? ExperienceLevel,
    string? Availability,
    string? PreferredWorkType,
    decimal? PreferredBudgetMin,
    decimal? PreferredBudgetMax,
    string? PreferredCurrency,
    string PreferredBudgetType,
    List<CategoryResponse> Categories,
    List<ProfileSkillResponse> Skills,
    List<ExperienceResponse> Experiences,
    List<PortfolioResponse> Portfolios,
    List<EducationResponse> Educations,
    List<CertificationResponse> Certifications,
    List<LanguageResponse> Languages,
    List<UserTrackResponse> Tracks,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    int ProfileCompletionPercentage,
    bool IsProfileCompleted,
    ProfileSectionsResponse CompletionSections
);
