using FreelanceRadar.Services.Ai;

namespace FreelanceRadar.Tests;

public class PrioritizationTests
{
    [Fact]
    public void Calculate_NormalizesAvailableWeights()
    {
        var input = new PrioritizationInput(
            1, 80, 90, 100, null, 85, 75,
            "Eligible", "NotVerified");

        var result = PrioritizationCalculator.Calculate(input);

        Assert.InRange(result.PriorityScore, 0, 100);
        Assert.Equal("StrongPriority", result.PriorityLabel);
        Assert.Contains("ClientHistory", result.MissingInformation);
    }

    [Theory]
    [InlineData(49, "LowPriority")]
    [InlineData(50, "ConsiderPriority")]
    [InlineData(69, "ConsiderPriority")]
    [InlineData(70, "StrongPriority")]
    [InlineData(84, "StrongPriority")]
    [InlineData(85, "ExcellentPriority")]
    [InlineData(100, "ExcellentPriority")]
    public void LabelBands_AreDocumentedByTheImplementation(int score, string label)
    {
        Assert.Equal(label, PrioritizationCalculator.GetPriorityLabel(score));
    }

    [Fact]
    public void MissingMatchScore_IsNotTreatedAsZero()
    {
        var input = new PrioritizationInput(
            2, null, 70, 100, 75, null, null,
            "Unknown", "NotVerified");

        var result = PrioritizationCalculator.Calculate(input);

        Assert.Contains("MatchScore", result.MissingInformation);
        Assert.Contains("BudgetFairness", result.MissingInformation);
        Assert.Contains("ProjectClarity", result.MissingInformation);
    }
}
