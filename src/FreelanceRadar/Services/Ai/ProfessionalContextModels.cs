namespace FreelanceRadar.Services.Ai;

public sealed record ProfessionalContext(
    ProfessionalProfileContext? Profile,
    IReadOnlyList<ProfessionalTrackContext> Tracks,
    IReadOnlyList<ProfessionalSkillContext> Skills,
    IReadOnlyList<ProfessionalExperienceContext> Experience,
    IReadOnlyList<ProfessionalPortfolioContext> Portfolio,
    IReadOnlyList<ProfessionalEducationContext> Education,
    IReadOnlyList<ProfessionalCertificationContext> Certifications,
    IReadOnlyList<ProfessionalLanguageContext> Languages,
    IReadOnlyList<ProfessionalPreferenceContext> Preferences,
    IReadOnlyList<string> VerifiedAdditionalInfo,
    bool WasTruncated);

public sealed record ProfessionalProfileContext(
    string? Headline,
    string? Bio,
    decimal? YearsOfExperience,
    string? ExperienceLevel,
    string? Availability,
    string? PreferredWorkType,
    decimal? PreferredBudgetMin,
    decimal? PreferredBudgetMax,
    string? PreferredCurrency,
    string? PreferredBudgetType);

public sealed record ProfessionalTrackContext(string Name, string Level);
public sealed record ProfessionalSkillContext(string Name, string? Level);
public sealed record ProfessionalExperienceContext(
    string Title,
    string? Company,
    DateOnly StartDate,
    DateOnly? EndDate,
    string? Description);
public sealed record ProfessionalPortfolioContext(
    string Title,
    string? Role,
    string? Technologies,
    string? Description,
    string? ProjectUrl,
    DateOnly? CompletedAt);
public sealed record ProfessionalEducationContext(
    string Institution,
    string Degree,
    string? FieldOfStudy,
    DateOnly? StartDate,
    DateOnly? GraduationDate,
    string? Description);
public sealed record ProfessionalCertificationContext(
    string Name,
    string? IssuingOrganization,
    DateOnly? IssueDate,
    DateOnly? ExpiryDate,
    string? CredentialUrl);
public sealed record ProfessionalLanguageContext(string Language, string ProficiencyLevel);
public sealed record ProfessionalPreferenceContext(
    string PreferredBudgetType,
    string? PreferredWorkType,
    string? PreferredCurrency,
    decimal? PreferredBudgetMin,
    decimal? PreferredBudgetMax);
