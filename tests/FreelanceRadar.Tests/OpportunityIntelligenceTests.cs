using FreelanceRadar.Services.Ai;

namespace FreelanceRadar.Tests;

public class OpportunityIntelligenceTests
{
    [Fact]
    public void Calculate_NoClientOrBudgetEvidence_MarksFactorsUnavailable()
    {
        var input = new OpportunityIntelligenceInput(
            1,
            "Frontend project",
            "A short description.",
            null,
            null,
            null,
            "Mid",
            new[] { new OpportunityIntelligenceSkillInput(1, "React", true, "Intermediate") },
            null,
            new OpportunityIntelligenceProfileInput("Mid", 3m,
                new[] { "React" }, new[] { "Intermediate" }),
            Array.Empty<OpportunityIntelligenceProjectInput>(),
            Array.Empty<OpportunityIntelligenceTrackInput>());

        var result = OpportunityIntelligenceCalculator.Calculate(input);

        Assert.Contains(result.MissingFactors, name => name == "ClientHiringRate");
        Assert.Contains(result.MissingFactors, name => name == "ClientReliability");
        Assert.Contains(result.MissingFactors, name => name == "BudgetFairness");
        Assert.False(result.IsComplete);
        Assert.InRange(result.CoveragePercentage, 0, 100);
    }

    [Fact]
    public void Calculate_ProjectWithoutBudgetOrComplexity_MarksBudgetUnavailable()
    {
        var input = new OpportunityIntelligenceInput(
            2,
            "API work",
            "Build an API.",
            null,
            null,
            "USD",
            null,
            Array.Empty<OpportunityIntelligenceSkillInput>(),
            null,
            null,
            Array.Empty<OpportunityIntelligenceProjectInput>(),
            Array.Empty<OpportunityIntelligenceTrackInput>());

        var result = OpportunityIntelligenceCalculator.Calculate(input);
        var budget = result.Factors.Single(f => f.Name == "BudgetFairness");

        Assert.False(budget.IsAvailable);
        Assert.Null(budget.Score);
    }

    [Theory]
    [InlineData(49, "LowMatch")]
    [InlineData(50, "PotentialMatch")]
    [InlineData(69, "PotentialMatch")]
    [InlineData(70, "StrongMatch")]
    [InlineData(84, "StrongMatch")]
    [InlineData(85, "ExcellentMatch")]
    [InlineData(100, "ExcellentMatch")]
    public void RatingBands_UseDocumentedRanges(int score, string expected)
    {
        Assert.Equal(expected, OpportunityIntelligenceCalculator.RatingBands.Get(score));
    }

    [Fact]
    public void RatingBands_DocumentAllRanges()
    {
        Assert.Equal(
            "LowMatch: 0-49; PotentialMatch: 50-69; StrongMatch: 70-84; ExcellentMatch: 85-100.",
            OpportunityIntelligenceCalculator.RatingBands.DocumentedBands);
    }
}
