using FreelanceRadar.Dtos;

namespace FreelanceRadar.Services.Ai;

public static class OpportunityIntelligenceCalculator
{
    private const int SkillExperienceWeight = 40;
    private const int ClientHiringWeight = 40;
    private const int BudgetFairnessWeight = 10;
    private const int ClientReliabilityWeight = 6;
    private const int ProjectClarityWeight = 4;

    public static (int Score, string Rating, bool IsComplete, int CoveragePercentage,
        List<OpportunityIntelligenceFactor> Factors, List<string> MissingFactors)
        Calculate(OpportunityIntelligenceInput input)
    {
        var skill = CalculateSkillExperience(input);
        var hiring = CalculateClientHiring(input.Client);
        var budget = CalculateBudgetFairness(input);
        var reliability = CalculateClientReliability(input.Client);
        var clarity = CalculateProjectClarity(input);

        var factors = new List<OpportunityIntelligenceFactor>
        {
            skill,
            hiring,
            budget,
            reliability,
            clarity
        };
        var missing = factors.Where(f => !f.IsAvailable).Select(f => f.Name).ToList();
        var availableWeight = factors.Where(f => f.IsAvailable).Sum(f => f.Weight);
        var coverage = availableWeight;
        var isComplete = missing.Count == 0;

        var score = availableWeight == 0
            ? 0
            : (int)Math.Round(
                factors.Where(f => f.IsAvailable && f.Score.HasValue)
                    .Sum(f => f.Weight * f.Score!.Value) / (double)availableWeight,
                MidpointRounding.AwayFromZero);

        score = Math.Clamp(score, 0, 100);
        return (score, RatingBands.Get(score), isComplete, coverage, factors, missing);
    }

    private static OpportunityIntelligenceFactor CalculateSkillExperience(OpportunityIntelligenceInput input)
    {
        var usableProfile = input.Profile is not null;
        var hasRequirements = input.Skills.Count > 0;
        if (!usableProfile && !hasRequirements)
            return Unavailable("SkillExperienceMatch", SkillExperienceWeight, "Professional and opportunity skill evidence is missing.");

        var scores = new List<int>();
        var reasons = new List<string>();

        if (hasRequirements && input.Profile is not null)
        {
            var matched = input.Skills.Count(skill =>
                input.Profile.SkillNames.Contains(skill.Name, StringComparer.OrdinalIgnoreCase));
            var skillScore = (int)Math.Round(matched * 100d / input.Skills.Count, MidpointRounding.AwayFromZero);
            scores.Add(skillScore);
            reasons.Add($"{matched} of {input.Skills.Count} required skills are represented in the professional profile.");

            if (!string.IsNullOrWhiteSpace(input.ExperienceLevel))
            {
                var experienceScore = input.Profile.ExperienceLevel is null || input.ExperienceLevel is null
                    ? 50
                    : input.Profile.ExperienceLevel == input.ExperienceLevel
                        ? 100
                        : 70;
                scores.Add(experienceScore);
                reasons.Add("Profile experience level is compared with the opportunity experience level.");
            }
        }

        if (input.Projects.Count > 0)
        {
            var relevant = input.Projects.Count(project =>
                input.Skills.Any(skill =>
                    ($"{project.Title} {project.Technologies} {project.Description}").Contains(skill.Name, StringComparison.OrdinalIgnoreCase)));
            if (relevant > 0)
            {
                scores.Add(Math.Min(100, 70 + relevant * 10));
                reasons.Add("Relevant previous project evidence is available.");
            }
        }

        if (scores.Count == 0)
            return Unavailable("SkillExperienceMatch", SkillExperienceWeight, "There is insufficient skill, experience, or project evidence.");

        var score = (int)Math.Round(scores.Average(), MidpointRounding.AwayFromZero);
        return new OpportunityIntelligenceFactor("SkillExperienceMatch", SkillExperienceWeight, score, true,
            string.Join(" ", reasons));
    }

    private static OpportunityIntelligenceFactor CalculateClientHiring(OpportunityIntelligenceClientInput? client)
    {
        if (client is null || client.HiringRate is null || client.TotalProjectsPosted is null || client.TotalProjectsHired is null)
            return Unavailable("ClientHiringRate", ClientHiringWeight, "Hiring history data is missing.");

        var posted = client.TotalProjectsPosted.Value;
        var hired = client.TotalProjectsHired.Value;
        if (posted <= 0)
            return Unavailable("ClientHiringRate", ClientHiringWeight, "The client has no project history to evaluate.");

        var normalizedHiring = (int)Math.Round(Math.Clamp(client.HiringRate.Value, 0m, 100m), MidpointRounding.AwayFromZero);
        if (posted < 5)
            normalizedHiring = (int)Math.Round(normalizedHiring * 0.5m, MidpointRounding.AwayFromZero);
        else if (posted < 20)
            normalizedHiring = (int)Math.Round(normalizedHiring * 0.75m + 12.5m, MidpointRounding.AwayFromZero);

        normalizedHiring = Math.Clamp(normalizedHiring, 0, 100);
        return new OpportunityIntelligenceFactor("ClientHiringRate", ClientHiringWeight, normalizedHiring, true,
            $"Based on {posted} posted projects and {hired} hires; small-sample history is weighted conservatively.");
    }

    private static OpportunityIntelligenceFactor CalculateBudgetFairness(OpportunityIntelligenceInput input)
    {
        if (!input.BudgetMin.HasValue && !input.BudgetMax.HasValue)
            return Unavailable("BudgetFairness", BudgetFairnessWeight, "The opportunity budget is missing.");

        var hasComplexity = !string.IsNullOrWhiteSpace(input.Description) &&
                            input.Description.Length >= 150;
        var hasSkills = input.Skills.Count > 0;
        var hasDeliverableEvidence = !string.IsNullOrWhiteSpace(input.Description) &&
            (input.Description.Contains("deliverable", StringComparison.OrdinalIgnoreCase) ||
             input.Description.Contains("deadline", StringComparison.OrdinalIgnoreCase) ||
             input.Description.Contains("timeline", StringComparison.OrdinalIgnoreCase));

        if (!hasComplexity || !hasSkills)
            return Unavailable("BudgetFairness", BudgetFairnessWeight,
                "Project complexity and required-skill evidence are insufficient to judge budget fairness.");

        var budget = input.BudgetMax ?? input.BudgetMin ?? 0m;
        var skillLoad = input.Skills.Count(s => s.IsRequired);
        var estimatedMinimum = 50m * skillLoad;
        var score = budget >= estimatedMinimum * 4m ? 95
            : budget >= estimatedMinimum * 2m ? 85
            : budget >= estimatedMinimum ? 70
            : 55;

        if (!hasDeliverableEvidence)
            score = Math.Clamp(score - 10, 0, 100);

        return new OpportunityIntelligenceFactor("BudgetFairness", BudgetFairnessWeight, score, true,
            "Estimated from the budget, project description, required skills, and available deliverable or timeline evidence.");
    }

    private static OpportunityIntelligenceFactor CalculateClientReliability(OpportunityIntelligenceClientInput? client)
    {
        if (client is null)
            return Unavailable("ClientReliability", ClientReliabilityWeight, "Client reliability evidence is missing.");

        var evidence = new List<int>();
        var reasons = new List<string>();

        if (client.Rating.HasValue)
        {
            evidence.Add((int)Math.Round(client.Rating.Value / 5m * 100m, MidpointRounding.AwayFromZero));
            reasons.Add("Rating evidence is available.");
        }
        if (client.PaymentVerified.HasValue)
        {
            evidence.Add(client.PaymentVerified.Value ? 100 : 35);
            reasons.Add(client.PaymentVerified.Value ? "Payment verification is available." : "Payment is not verified.");
        }
        if (client.TotalReviews.HasValue)
        {
            evidence.Add(client.TotalReviews.Value >= 20 ? 100 : client.TotalReviews.Value > 0 ? 70 : 30);
            reasons.Add("Review history evidence is available.");
        }

        if (evidence.Count == 0)
            return Unavailable("ClientReliability", ClientReliabilityWeight,
                "Rating, payment verification, and review evidence are missing.");

        var score = (int)Math.Round(evidence.Average(), MidpointRounding.AwayFromZero);
        return new OpportunityIntelligenceFactor("ClientReliability", ClientReliabilityWeight, score, true,
            string.Join(" ", reasons));
    }

    private static OpportunityIntelligenceFactor CalculateProjectClarity(OpportunityIntelligenceInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Description) || input.Description.Length < 40)
            return Unavailable("ProjectClarity", ProjectClarityWeight, "The project description is missing or too short.");

        var score = 60;
        if (input.Description.Length >= 150) score += 15;
        if (input.Skills.Count > 0) score += 10;
        if (input.Description.Contains("deliverable", StringComparison.OrdinalIgnoreCase)) score += 10;
        if (input.Description.Contains("deadline", StringComparison.OrdinalIgnoreCase) ||
            input.Description.Contains("timeline", StringComparison.OrdinalIgnoreCase)) score += 5;

        score = Math.Clamp(score, 0, 100);
        return new OpportunityIntelligenceFactor("ProjectClarity", ProjectClarityWeight, score, true,
            "Assessed from description length, requirements, deliverables, and timeframe indicators.");
    }

    private static OpportunityIntelligenceFactor Unavailable(string name, int weight, string reason) =>
        new(name, weight, null, false, reason);

    public static class RatingBands
    {
        public const string ExcellentMatch = "ExcellentMatch";
        public const string StrongMatch = "StrongMatch";
        public const string PotentialMatch = "PotentialMatch";
        public const string LowMatch = "LowMatch";

        public static string Get(int score) => score switch
        {
            >= 85 => ExcellentMatch,
            >= 70 => StrongMatch,
            >= 50 => PotentialMatch,
            _ => LowMatch
        };

        public static string DocumentedBands =>
            "LowMatch: 0-49; PotentialMatch: 50-69; StrongMatch: 70-84; ExcellentMatch: 85-100.";
    }
}
