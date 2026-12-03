using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FreelanceRadar.Models;

namespace FreelanceRadar.Tests;

public sealed class PrioritizationRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string Url = "/api/opportunities";

    [Fact]
    public async Task Prioritization_EndpointsRequireAuthentication()
    {
        using var client = factory.CreateClient();
        var responses = new[]
        {
            await client.GetAsync($"{Url}/prioritized"),
            await client.GetAsync($"{Url}/1/priority"),
            await client.GetAsync($"{Url}/99999/priority")
        };
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
    }

    [Fact]
    public async Task Prioritization_ListReturnsRankedPaginatedResultsAndUserSpecificMatchEvidence()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        await factory.WithDbAsync(async db =>
        {
            db.MatchResults.AddRange(
                new MatchResult { UserId = alice.Id, OpportunityId = 1, Score = 88, AnalysisJson = "{}" },
                new MatchResult { UserId = bob.Id, OpportunityId = 1, Score = 17, AnalysisJson = "{}" });
            await db.SaveChangesAsync();
        });
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);

        var aliceResponse = await aliceClient.GetAsync($"{Url}/prioritized?page=1&pageSize=2");
        var aliceBody = await aliceResponse.Content.ReadFromJsonAsync<JsonElement>();
        var aliceAll = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}/prioritized?pageSize=100");
        var bobAll = await bobClient.GetFromJsonAsync<JsonElement>($"{Url}/prioritized?pageSize=100");
        var aliceOpportunity = aliceAll.GetProperty("items").EnumerateArray()
            .Single(item => item.GetProperty("opportunity").GetProperty("id").GetInt32() == 1);
        var bobOpportunity = bobAll.GetProperty("items").EnumerateArray()
            .Single(item => item.GetProperty("opportunity").GetProperty("id").GetInt32() == 1);

        Assert.Equal(HttpStatusCode.OK, aliceResponse.StatusCode);
        Assert.Equal(2, aliceBody.GetProperty("items").GetArrayLength());
        Assert.Equal(6, aliceBody.GetProperty("totalCount").GetInt32());
        Assert.Equal(3, aliceBody.GetProperty("totalPages").GetInt32());
        Assert.True(aliceBody.GetProperty("hasNextPage").GetBoolean());
        Assert.Equal(1, aliceBody.GetProperty("items")[0].GetProperty("rank").GetInt32());
        Assert.Equal(2, aliceBody.GetProperty("items")[1].GetProperty("rank").GetInt32());
        Assert.Equal(88, aliceOpportunity.GetProperty("matchScore").GetInt32());
        Assert.Equal(17, bobOpportunity.GetProperty("matchScore").GetInt32());
        Assert.All(aliceAll.GetProperty("items").EnumerateArray(), item =>
        {
            Assert.InRange(item.GetProperty("priorityScore").GetInt32(), 0, 100);
            Assert.False(string.IsNullOrWhiteSpace(item.GetProperty("priorityLabel").GetString()));
            Assert.True(item.TryGetProperty("eligibilityStatus", out _));
            Assert.True(item.TryGetProperty("applicationLimitStatus", out _));
            Assert.True(item.TryGetProperty("recommendationReasons", out _));
            Assert.True(item.TryGetProperty("missingInformation", out _));
        });
    }

    [Fact]
    public async Task Prioritization_DetailSeparatesEligibilityAndMissingEvidence()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        await factory.WithDbAsync(async db =>
        {
            db.MatchResults.Add(new MatchResult
            {
                UserId = alice.Id, OpportunityId = 1, Score = 70, AnalysisJson = "{}"
            });
            db.UserPlatformConnections.Add(new UserPlatformConnection
            {
                UserId = alice.Id,
                PlatformId = 1,
                ConnectionMethod = PlatformConnectionMethod.ManualPlatformLink,
                ConnectionStatus = PlatformConnectionStatus.Connected
            });
            await db.SaveChangesAsync();
        });
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}/1/priority");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, body.GetProperty("opportunityId").GetInt32());
        Assert.InRange(body.GetProperty("priorityScore").GetInt32(), 0, 100);
        Assert.Equal("Eligible", body.GetProperty("eligibilityStatus").GetString());
        Assert.Equal("NotVerified", body.GetProperty("applicationLimitStatus").GetString());
        Assert.Contains("ApplicationLimit", body.GetProperty("missingInformation").EnumerateArray()
            .Select(item => item.GetString()));
        Assert.True(body.TryGetProperty("recommendationReasons", out _));
    }

    [Theory]
    [InlineData("?page=0", "page")]
    [InlineData("?pageSize=0", "pageSize")]
    [InlineData("?pageSize=101", "pageSize")]
    [InlineData("?page=2147483647&pageSize=100", "page")]
    public async Task Prioritization_InvalidPaginationReturnsFieldErrors(string query, string field)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}/prioritized{query}");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task Prioritization_UnknownOpportunityReturnsNotFoundAndNonpositiveIdIsBadRequest()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var missing = await client.GetAsync($"{Url}/99999/priority");
        var invalid = await client.GetAsync($"{Url}/0/priority");
        var invalidBody = await invalid.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.True(invalidBody.GetProperty("errors").TryGetProperty("opportunityId", out _));
    }
}
