using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FreelanceRadar.Models;
using Microsoft.EntityFrameworkCore;

namespace FreelanceRadar.Tests;

public sealed class DashboardRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string Url = "/api/dashboard";

    [Fact]
    public async Task Dashboard_RequiresAuthentication()
    {
        using var client = factory.CreateClient();
        var response = await client.GetAsync(Url);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_ReturnsOwnedSummaryCountsAndBoundedRecommendations()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        await factory.WithDbAsync(async db =>
        {
            var profile = await db.FreelancerProfiles.SingleAsync(p => p.UserId == alice.Id);
            profile.FullName = "Alice Regression";
            profile.Headline = "Backend Developer";
            profile.Bio = "Alice profile summary.";
            profile.Country = "Egypt";
            var opportunity = await db.Opportunities.SingleAsync(o => o.Id == 1);
            opportunity.PublishedAt = DateTime.UtcNow;
            db.MatchResults.AddRange(
                new MatchResult { UserId = alice.Id, OpportunityId = 1, Score = 90, AnalysisJson = "{}" },
                new MatchResult { UserId = alice.Id, OpportunityId = 2, Score = 80, AnalysisJson = "{}" },
                new MatchResult { UserId = bob.Id, OpportunityId = 3, Score = 100, AnalysisJson = "{}" });
            db.SavedOpportunities.Add(new SavedOpportunity { UserId = alice.Id, OpportunityId = 1 });
            db.SavedOpportunities.Add(new SavedOpportunity { UserId = bob.Id, OpportunityId = 2 });
            db.Applications.Add(new Application
            {
                UserId = alice.Id, OpportunityId = 1, PlatformId = 1, ProjectTitleSnapshot = "Alice application",
                Status = ApplicationStatus.Accepted
            });
            db.Applications.Add(new Application
            {
                UserId = bob.Id, OpportunityId = 2, PlatformId = 2, ProjectTitleSnapshot = "Bob application",
                Status = ApplicationStatus.Rejected
            });
            await db.SaveChangesAsync();
        });
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}?recommendationsLimit=1");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Alice", body.GetProperty("user").GetProperty("firstName").GetString());
        Assert.Equal("Regression", body.GetProperty("user").GetProperty("lastName").GetString());
        Assert.Equal(10, body.GetProperty("user").GetProperty("profileCompletionPercentage").GetInt32());
        Assert.Equal(1, body.GetProperty("insights").GetProperty("newOpportunitiesCount").GetInt32());
        Assert.Equal(2, body.GetProperty("insights").GetProperty("strongMatchesCount").GetInt32());
        Assert.Equal(1, body.GetProperty("recommendedOpportunities").GetArrayLength());
        Assert.Equal(1, body.GetProperty("recommendedOpportunities")[0].GetProperty("opportunityId").GetInt32());
        Assert.Equal(1, body.GetProperty("savedOpportunitiesCount").GetInt32());
        Assert.Equal(1, body.GetProperty("applicationSummary").GetProperty("totalApplied").GetInt32());
        Assert.Equal(1, body.GetProperty("applicationSummary").GetProperty("accepted").GetInt32());
        Assert.Equal(0, body.GetProperty("applicationSummary").GetProperty("rejected").GetInt32());
        Assert.True(body.TryGetProperty("preferences", out _));
    }

    [Fact]
    public async Task Dashboard_EmptyUserReceivesEmptyCollectionsAndZeroCounts()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        await factory.WithDbAsync(async db =>
        {
            var profile = await db.FreelancerProfiles.SingleOrDefaultAsync(p => p.UserId == alice.Id);
            if (profile is not null) db.FreelancerProfiles.Remove(profile);
            await db.SaveChangesAsync();
        });
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync(Url);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("user").GetProperty("firstName").ValueKind);
        Assert.Equal(0, body.GetProperty("user").GetProperty("profileCompletionPercentage").GetInt32());
        Assert.Equal(JsonValueKind.Array, body.GetProperty("recommendedOpportunities").ValueKind);
        Assert.Empty(body.GetProperty("recommendedOpportunities").EnumerateArray());
        Assert.Equal(0, body.GetProperty("savedOpportunitiesCount").GetInt32());
        Assert.Equal(0, body.GetProperty("applicationSummary").GetProperty("totalApplied").GetInt32());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public async Task Dashboard_InvalidRecommendationLimitReturnsFieldError(int limit)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}?recommendationsLimit={limit}");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty("recommendationsLimit", out _));
    }
}
