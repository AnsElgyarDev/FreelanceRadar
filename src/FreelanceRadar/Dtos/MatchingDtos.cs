namespace FreelanceRadar.Dtos;

public record MatchAnalysisResponse(
    OpportunitySummary Opportunity,
    int Score,
    int? SkillsMatchScore,
    int? ExperienceMatchScore,
    int? CategoryMatchScore,
    int? BudgetMatchScore,
    List<string> RelevantSkills,
    List<string> MissingSkills,
    List<string> Reasons,
    string Explanation,
    DateTime CalculatedAt);

public record RefreshMatchingResponse(int RefreshedCount, DateTime RefreshedAt);
