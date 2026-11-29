using FreelanceRadar.Models;

namespace FreelanceRadar.Services;

internal sealed record MatchingUserProfile(
    FreelancerProfile? Profile,
    Dictionary<int, UserSkill> Skills,
    HashSet<int> CategoryIds,
    PreferredBudgetType? PreferredBudgetType);

internal sealed record MatchingAnalysisData(
    int Score,
    int? SkillsMatchScore,
    int? ExperienceMatchScore,
    int? CategoryMatchScore,
    int? BudgetMatchScore,
    List<string> RelevantSkills,
    List<string> MissingSkills,
    List<string> Reasons,
    string Explanation);

internal static class MatchingCalculator
{
    private const int SkillsWeight = 60;
    private const int ExperienceWeight = 20;
    private const int CategoryWeight = 10;
    private const int BudgetWeight = 10;

    public static MatchingAnalysisData Calculate(Opportunity opportunity, MatchingUserProfile user)
    {
        var factors = new List<(int Weight, int Score)>();
        var reasons = new List<string>();
        var relevantSkills = new List<string>();
        var missingSkills = new List<string>();

        var opportunitySkills = opportunity.OpportunitySkills.ToList();
        var skillRequirements = opportunitySkills.Where(s => s.IsRequired).ToList();
        if (skillRequirements.Count == 0) skillRequirements = opportunitySkills;

        int? skillsScore = null;
        if (skillRequirements.Count == 0)
        {
            reasons.Add("No opportunity skill requirements are available.");
        }
        else
        {
            relevantSkills = opportunitySkills
                .Where(s => MeetsSkillRequirement(s, user.Skills))
                .Select(s => s.Skill.Name)
                .Distinct()
                .OrderBy(name => name)
                .ToList();
            missingSkills = skillRequirements
                .Where(s => !MeetsSkillRequirement(s, user.Skills))
                .Select(s => s.Skill.Name)
                .Distinct()
                .OrderBy(name => name)
                .ToList();

            if (user.Skills.Count == 0)
            {
                reasons.Add("Skill fit was not scored because your profile has no skills yet.");
            }
            else
            {
                var matched = skillRequirements.Count(s => MeetsSkillRequirement(s, user.Skills));
                skillsScore = Percent(matched, skillRequirements.Count);
                factors.Add((SkillsWeight, skillsScore.Value));
                reasons.Add($"Your skills meet {matched} of {skillRequirements.Count} opportunity skill requirements.");
            }
        }

        int? experienceScore = null;
        if (user.Profile?.ExperienceLevel is { } userLevel && opportunity.ExperienceLevel is { } requiredLevel)
        {
            experienceScore = Math.Max(0, 100 - Math.Max(0, LevelRank(requiredLevel) - LevelRank(userLevel)) * 25);
            factors.Add((ExperienceWeight, experienceScore.Value));
            reasons.Add(experienceScore == 100
                ? $"Your experience level ({userLevel}) meets the opportunity level ({requiredLevel})."
                : $"Your experience level ({userLevel}) is below the opportunity level ({requiredLevel}).");
        }

        int? categoryScore = null;
        if (opportunity.CategoryId is { } categoryId && user.CategoryIds.Count > 0)
        {
            categoryScore = user.CategoryIds.Contains(categoryId) ? 100 : 0;
            factors.Add((CategoryWeight, categoryScore.Value));
            reasons.Add(categoryScore == 100
                ? "The opportunity is in one of your preferred categories."
                : "The opportunity is outside your preferred categories.");
        }

        var budgetScores = new List<int>();
        if (user.PreferredBudgetType is { } budgetType && budgetType != PreferredBudgetType.Any)
        {
            var typeScore = budgetType.ToString() == opportunity.BudgetType.ToString() ? 100 : 0;
            budgetScores.Add(typeScore);
            reasons.Add(typeScore == 100
                ? $"The opportunity uses your preferred {budgetType} budget type."
                : $"The opportunity uses {opportunity.BudgetType}, not your preferred {budgetType} budget type.");
        }

        if (user.Profile is { } profile &&
            (profile.PreferredBudgetMin is not null || profile.PreferredBudgetMax is not null) &&
            (opportunity.BudgetMin is not null || opportunity.BudgetMax is not null) &&
            string.Equals(profile.PreferredCurrency, opportunity.Currency, StringComparison.OrdinalIgnoreCase))
        {
            var overlaps = (profile.PreferredBudgetMax is null || opportunity.BudgetMin is null ||
                            profile.PreferredBudgetMax >= opportunity.BudgetMin) &&
                           (opportunity.BudgetMax is null || profile.PreferredBudgetMin is null ||
                            opportunity.BudgetMax >= profile.PreferredBudgetMin);
            var rangeScore = overlaps ? 100 : 0;
            budgetScores.Add(rangeScore);
            reasons.Add(rangeScore == 100
                ? "The opportunity budget overlaps your preferred budget range."
                : "The opportunity budget is outside your preferred budget range.");
        }

        int? budgetScore = null;
        if (budgetScores.Count > 0)
        {
            budgetScore = (int)Math.Round(budgetScores.Average(), MidpointRounding.AwayFromZero);
            factors.Add((BudgetWeight, budgetScore.Value));
        }

        var score = factors.Count == 0
            ? 50
            : (int)Math.Round(
                factors.Sum(f => f.Weight * f.Score) / (double)factors.Sum(f => f.Weight),
                MidpointRounding.AwayFromZero);

        var explanation = factors.Count == 0
            ? "There is not enough profile or opportunity information to assess this match yet."
            : $"The score uses {factors.Count} matching factors with available information.";

        if (reasons.Count == 0)
            reasons.Add("Add profile details, skills, or preferences to assess this match.");

        return new MatchingAnalysisData(
            Math.Clamp(score, 0, 100),
            skillsScore,
            experienceScore,
            categoryScore,
            budgetScore,
            relevantSkills,
            missingSkills,
            reasons,
            explanation);
    }

    private static bool MeetsSkillRequirement(OpportunitySkill requirement, Dictionary<int, UserSkill> skills)
    {
        if (!skills.TryGetValue(requirement.SkillId, out var userSkill)) return false;
        if (requirement.MinimumLevel is null || userSkill.Level is null) return true;
        return SkillRank(userSkill.Level.Value) >= SkillRank(requirement.MinimumLevel.Value);
    }

    private static int LevelRank(ExperienceLevel level) => level switch
    {
        ExperienceLevel.Junior => 0,
        ExperienceLevel.Mid => 1,
        ExperienceLevel.Senior => 2,
        ExperienceLevel.Expert => 3,
        _ => 0
    };

    private static int SkillRank(SkillLevel level) => level switch
    {
        SkillLevel.Beginner => 0,
        SkillLevel.Intermediate => 1,
        SkillLevel.Advanced => 2,
        SkillLevel.Expert => 3,
        _ => 0
    };

    private static int Percent(int numerator, int denominator) =>
        (int)Math.Round(numerator * 100d / denominator, MidpointRounding.AwayFromZero);
}
