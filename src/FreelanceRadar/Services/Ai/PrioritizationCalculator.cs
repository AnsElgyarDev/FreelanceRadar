namespace FreelanceRadar.Services.Ai;

public static class PrioritizationCalculator
{
    private const int MatchWeight = 40;
    private const int OpportunityWeight = 40;
    private const int ClientHistoryWeight = 8;
    private const int BudgetFairnessWeight = 6;
    private const int ProjectClarityWeight = 6;

    public static PrioritizationResult Calculate(PrioritizationInput input)
    {
        var factors = new[]
        {
            new PrioritizationFactorResult("MatchScore", MatchWeight, input.MatchScore, input.MatchScore.HasValue,
                input.MatchScore.HasValue ? "The P1 matching score is available." : "The P1 matching score is missing."),
            new PrioritizationFactorResult("OpportunityScore", OpportunityWeight, input.OpportunityScore, input.OpportunityScore.HasValue,
                input.OpportunityScore.HasValue ? "The AI opportunity score is available." : "The AI opportunity score is missing."),
            new PrioritizationFactorResult("ClientHistory", ClientHistoryWeight, input.ClientHistoryScore, input.ClientHistoryScore.HasValue,
                input.ClientHistoryScore.HasValue ? "Client history evidence is available." : "Client history evidence is missing."),
            new PrioritizationFactorResult("BudgetFairness", BudgetFairnessWeight, input.BudgetFairnessScore, input.BudgetFairnessScore.HasValue,
                input.BudgetFairnessScore.HasValue ? "Budget fairness evidence is available." : "Budget fairness evidence is missing."),
            new PrioritizationFactorResult("ProjectClarity", ProjectClarityWeight, input.ProjectClarityScore, input.ProjectClarityScore.HasValue,
                input.ProjectClarityScore.HasValue ? "Project clarity evidence is available." : "Project clarity evidence is missing.")
        };

        var available = factors.Where(f => f.IsAvailable && f.Score.HasValue).ToList();
        var availableWeight = available.Sum(f => f.Weight);
        var coverage = availableWeight;
        var score = availableWeight == 0
            ? 0
            : (int)Math.Round(available.Sum(f => f.Weight * f.Score!.Value) / (double)availableWeight, MidpointRounding.AwayFromZero);
        score = Math.Clamp(score, 0, 100);

        var missing = factors.Where(f => !f.IsAvailable).Select(f => f.Name).ToList();
        if (input.EligibilityStatus == "Unknown") missing.Add("PlatformEligibility");
        if (input.ApplicationLimitStatus == "NotVerified") missing.Add("ApplicationLimit");

        var reasons = new List<string>();
        if (input.MatchScore.HasValue) reasons.Add($"Match score is {input.MatchScore.Value}/100.");
        if (input.OpportunityScore.HasValue) reasons.Add($"Opportunity score is {input.OpportunityScore.Value}/100.");
        if (input.ClientHistoryScore.HasValue) reasons.Add($"Client history supports the opportunity.");
        if (input.BudgetFairnessScore.HasValue) reasons.Add($"Budget fairness factor is available.");
        if (input.ProjectClarityScore.HasValue) reasons.Add($"Project clarity factor is available.");
        if (input.EligibilityStatus == "Eligible") reasons.Add("Platform eligibility is verified as eligible.");
        if (input.EligibilityStatus == "Ineligible") reasons.Add("Platform eligibility is verified as ineligible.");

        return new PrioritizationResult(
            input.OpportunityId,
            score,
            GetPriorityLabel(score),
            coverage,
            factors,
            reasons,
            missing.Distinct().ToList(),
            input.EligibilityStatus,
            input.ApplicationLimitStatus);
    }

    public static string GetPriorityLabel(int score) => score switch
    {
        >= 85 => "ExcellentPriority",
        >= 70 => "StrongPriority",
        >= 50 => "ConsiderPriority",
        _ => "LowPriority"
    };

    public static string DocumentedLabelBands =>
        "LowPriority: 0-49; ConsiderPriority: 50-69; StrongPriority: 70-84; ExcellentPriority: 85-100.";
}
