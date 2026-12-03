using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FreelanceRadar.Models;
using FreelanceRadar.Services.Ai;
using Microsoft.EntityFrameworkCore;

namespace FreelanceRadar.Tests;

public sealed class OpportunityIntelligenceRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string Url = "/api/intelligence/opportunities";

    [Fact]
    public async Task Intelligence_EndpointsRequireAuthentication()
    {
        using var client = factory.CreateClient();
        var responses = new[]
        {
            await client.GetAsync($"{Url}/1/score"),
            await client.GetAsync($"{Url}/1/factors"),
            await client.GetAsync($"{Url}/1/client")
        };
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
    }

    [Fact]
    public async Task Intelligence_ScoreUsesSpecifiedWeightsAndNormalizedWeightedAverage()
    {
        factory.AiProvider.Clear();
        factory.AiProvider.Enqueue(AiProviderResult.Success("Analysis explanation from the test provider."));
        var alice = await factory.RegisterAndLoginAsync("alice");
        await SeedCompleteEvidenceAsync(alice.Id);
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}/1/score");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var factors = body.GetProperty("factors").EnumerateArray().ToArray();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, body.GetProperty("opportunityId").GetInt32());
        Assert.Equal(new[] { 40, 40, 10, 6, 4 }, factors.Select(factor => factor.GetProperty("weight").GetInt32()));
        Assert.All(factors, factor =>
        {
            Assert.True(factor.GetProperty("isAvailable").GetBoolean());
            Assert.InRange(factor.GetProperty("score").GetInt32(), 0, 100);
        });
        var weightedScore = factors.Sum(factor =>
            factor.GetProperty("weight").GetInt32() * factor.GetProperty("score").GetInt32()) / 100d;
        Assert.Equal((int)Math.Round(weightedScore, MidpointRounding.AwayFromZero), body.GetProperty("score").GetInt32());
        Assert.InRange(body.GetProperty("score").GetInt32(), 0, 100);
        Assert.Equal(100, body.GetProperty("coveragePercentage").GetInt32());
        Assert.True(body.GetProperty("isComplete").GetBoolean());
        Assert.Empty(body.GetProperty("missingFactors").EnumerateArray());
        Assert.Equal("Generated", body.GetProperty("aiStatus").GetString());
        Assert.Equal("Analysis explanation from the test provider.", body.GetProperty("summary").GetString());
    }

    [Fact]
    public async Task Intelligence_MissingEvidenceRemainsUnavailableAndScoreUsesAvailableFactorsOnly()
    {
        factory.AiProvider.Clear();
        factory.AiProvider.Enqueue(AiProviderResult.Success("Deterministic explanation."));
        var alice = await factory.RegisterAndLoginAsync("alice");
        var opportunityId = await CreateOpportunityWithMissingEvidenceAsync();
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}/{opportunityId}/score");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var factors = body.GetProperty("factors").EnumerateArray().ToArray();
        var missing = body.GetProperty("missingFactors").EnumerateArray()
            .Select(item => item.GetString()).ToArray();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(body.GetProperty("isComplete").GetBoolean());
        Assert.InRange(body.GetProperty("coveragePercentage").GetInt32(), 0, 100);
        Assert.Equal(
            new[] { "SkillExperienceMatch", "ClientHiringRate", "BudgetFairness", "ClientReliability", "ProjectClarity" },
            missing);
        Assert.All(factors.Where(factor => !factor.GetProperty("isAvailable").GetBoolean()),
            factor => Assert.Equal(JsonValueKind.Null, factor.GetProperty("score").ValueKind));
        var available = factors.Where(factor => factor.GetProperty("isAvailable").GetBoolean()).ToArray();
        var effectiveWeight = available.Sum(factor => factor.GetProperty("weight").GetInt32());
        Assert.InRange(body.GetProperty("score").GetInt32(), 0, 100);
        Assert.Equal(effectiveWeight, body.GetProperty("coveragePercentage").GetInt32());
    }

    [Fact]
    public async Task Intelligence_FactorsAndClientResponsesExposeOnlyDocumentedData()
    {
        factory.AiProvider.Clear();
        factory.AiProvider.Enqueue(AiProviderResult.Success("Score summary."));
        factory.AiProvider.Enqueue(AiProviderResult.Success("Factor summary."));
        factory.AiProvider.Enqueue(AiProviderResult.Success("Client summary."));
        var alice = await factory.RegisterAndLoginAsync("alice");
        await SeedCompleteEvidenceAsync(alice.Id);
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var scoreResponse = await client.GetAsync($"{Url}/1/score");
        var score = await scoreResponse.Content.ReadFromJsonAsync<JsonElement>();
        var factorsResponse = await client.GetAsync($"{Url}/1/factors");
        var factors = await factorsResponse.Content.ReadFromJsonAsync<JsonElement>();
        var clientResponse = await client.GetAsync($"{Url}/1/client");
        var clientBody = await clientResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, factorsResponse.StatusCode);
        Assert.Equal(score.GetProperty("coveragePercentage").GetInt32(), factors.GetProperty("coveragePercentage").GetInt32());
        Assert.Equal(score.GetProperty("isComplete").GetBoolean(), factors.GetProperty("isComplete").GetBoolean());
        Assert.Equal(score.GetProperty("factors").GetArrayLength(), factors.GetProperty("factors").GetArrayLength());
        Assert.True(factors.TryGetProperty("missingFactors", out _));
        Assert.Equal(HttpStatusCode.OK, clientResponse.StatusCode);
        Assert.Equal("Northwind Demo", clientBody.GetProperty("displayName").GetString());
        Assert.Equal(4.5m, clientBody.GetProperty("rating").GetDecimal());
        Assert.Equal(10, clientBody.GetProperty("totalProjectsPosted").GetInt32());
        Assert.Equal(8, clientBody.GetProperty("totalProjectsHired").GetInt32());
        Assert.True(clientBody.GetProperty("paymentVerified").GetBoolean());
        Assert.True(clientBody.TryGetProperty("factors", out _));
        Assert.False(string.IsNullOrWhiteSpace(clientBody.GetProperty("summary").GetString()));
    }

    [Theory]
    [InlineData("/score")]
    [InlineData("/factors")]
    [InlineData("/client")]
    public async Task Intelligence_UnknownOpportunityReturnsNotFound(string suffix)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}/99999{suffix}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(AiProviderFailure.ProviderTimeout, "ProviderTimeout")]
    [InlineData(AiProviderFailure.ProviderUnavailable, "ProviderUnavailable")]
    [InlineData(AiProviderFailure.InvalidResponse, "InvalidResponse")]
    [InlineData(AiProviderFailure.RateLimited, "RateLimited")]
    [InlineData(AiProviderFailure.TokenOrUsageLimit, "TokenOrUsageLimit")]
    public async Task Intelligence_ProviderFailureIsReportedWithoutFabricatingProviderSummary(
        AiProviderFailure failure,
        string expectedStatus)
    {
        factory.AiProvider.Clear();
        factory.AiProvider.Enqueue(AiProviderResult.Failed(failure));
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}/1/score");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expectedStatus, body.GetProperty("aiStatus").GetString());
        Assert.DoesNotContain("Deterministic fake provider response.", body.GetProperty("summary").GetString());
    }

    private async Task SeedCompleteEvidenceAsync(Guid userId)
    {
        await factory.WithDbAsync(async db =>
        {
            var profile = await db.FreelancerProfiles.SingleAsync(p => p.UserId == userId);
            profile.FullName = "Alice Regression";
            profile.Headline = "Backend Developer";
            profile.Bio = "Confirmed profile";
            profile.Country = "Egypt";
            profile.ExperienceLevel = ExperienceLevel.Mid;
            db.UserSkills.AddRange(
                new UserSkill { UserId = userId, SkillId = 3, Level = SkillLevel.Advanced },
                new UserSkill { UserId = userId, SkillId = 5, Level = SkillLevel.Intermediate });
            db.UserProfessionalTracks.Add(new UserProfessionalTrack
            {
                UserId = userId,
                ProfessionalTrackId = 1,
                Level = ExperienceLevel.Mid
            });
            var opportunity = await db.Opportunities.SingleAsync(o => o.Id == 1);
            opportunity.Description = "Build the API with tested deliverables, clear deadlines, integration details, and a documented project timeline. " +
                                     "The final deliverable includes the production-ready API, integration tests, and deployment documentation.";
            var client = await db.Clients.SingleAsync(c => c.Id == 1);
            client.Rating = 4.5m;
            client.TotalProjectsPosted = 10;
            client.TotalProjectsHired = 8;
            client.HiringRate = 80m;
            client.PaymentVerified = true;
            client.TotalReviews = 25;
            await db.SaveChangesAsync();
        });
    }

    private Task<int> CreateOpportunityWithMissingEvidenceAsync() =>
        factory.WithDbAsync(async db =>
        {
            var opportunity = new Opportunity
            {
                Title = "Brief evidence-free opportunity",
                Description = "Short listing.",
                BudgetType = OpportunityBudgetType.Fixed,
                SourceType = OpportunitySourceType.Demo,
                DataStatus = OpportunityDataStatus.Available,
                IsActive = true
            };
            db.Opportunities.Add(opportunity);
            await db.SaveChangesAsync();
            return opportunity.Id;
        });
}
