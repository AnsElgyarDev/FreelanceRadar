using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FreelanceRadar.Models;
using Microsoft.EntityFrameworkCore;

namespace FreelanceRadar.Tests;

public sealed class MatchingRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string Url = "/api/matching";

    [Fact]
    public async Task Matching_EndpointsRequireAuthentication()
    {
        using var client = factory.CreateClient();
        var responses = new[]
        {
            await client.GetAsync(Url),
            await client.PostAsync($"{Url}/refresh", null),
            await client.GetAsync($"{Url}/1"),
            await client.GetAsync($"{Url}/99999")
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
    }

    [Fact]
    public async Task Matching_ListCalculatesAndReturnsPaginatedAnalysisWithoutCrossUserRows()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        await factory.WithDbAsync(async db =>
        {
            db.MatchResults.Add(new MatchResult
            {
                UserId = bob.Id,
                OpportunityId = 1,
                Score = 99,
                AnalysisJson = """{"Score":99,"SkillsMatchScore":99,"ExperienceMatchScore":null,"CategoryMatchScore":null,"BudgetMatchScore":null,"RelevantSkills":[],"MissingSkills":[],"Reasons":[],"Explanation":"Bob-only score"}"""
            });
            await db.SaveChangesAsync();
        });
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);

        var aliceResponse = await aliceClient.GetAsync($"{Url}?page=1&pageSize=2");
        var aliceBody = await aliceResponse.Content.ReadFromJsonAsync<JsonElement>();
        var aliceAll = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}?pageSize=100");
        var bobBody = await bobClient.GetFromJsonAsync<JsonElement>($"{Url}?pageSize=100");

        Assert.Equal(HttpStatusCode.OK, aliceResponse.StatusCode);
        Assert.Equal(2, aliceBody.GetProperty("items").GetArrayLength());
        Assert.Equal(6, aliceBody.GetProperty("totalCount").GetInt32());
        Assert.Equal(3, aliceBody.GetProperty("totalPages").GetInt32());
        Assert.True(aliceBody.GetProperty("hasNextPage").GetBoolean());
        Assert.False(aliceBody.GetProperty("hasPreviousPage").GetBoolean());
        Assert.All(aliceAll.GetProperty("items").EnumerateArray(), item =>
        {
            Assert.InRange(item.GetProperty("score").GetInt32(), 0, 100);
            Assert.True(item.TryGetProperty("opportunity", out _));
            Assert.True(item.TryGetProperty("relevantSkills", out _));
            Assert.True(item.TryGetProperty("missingSkills", out _));
            Assert.True(item.TryGetProperty("reasons", out _));
            Assert.True(item.TryGetProperty("explanation", out _));
            Assert.True(item.TryGetProperty("calculatedAt", out _));
        });
        Assert.Equal(99, bobBody.GetProperty("items")[0].GetProperty("score").GetInt32());
        Assert.NotEqual(99, aliceAll.GetProperty("items").EnumerateArray()
            .Single(item => item.GetProperty("opportunity").GetProperty("id").GetInt32() == 1)
            .GetProperty("score").GetInt32());
    }

    [Fact]
    public async Task Matching_DetailsReturnAnalysisAndUnknownOpportunityIsNotFound()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}/1");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var missing = await client.GetAsync($"{Url}/99999");
        var invalid = await client.GetAsync($"{Url}/0");
        var invalidBody = await invalid.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.InRange(body.GetProperty("score").GetInt32(), 0, 100);
        Assert.Equal(1, body.GetProperty("opportunity").GetProperty("id").GetInt32());
        Assert.Equal(JsonValueKind.Array, body.GetProperty("relevantSkills").ValueKind);
        Assert.Equal(JsonValueKind.Array, body.GetProperty("missingSkills").ValueKind);
        Assert.Equal(JsonValueKind.Array, body.GetProperty("reasons").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.True(invalidBody.GetProperty("errors").TryGetProperty("opportunityId", out _));
    }

    [Fact]
    public async Task Matching_RefreshUpdatesOnlyCallerAndReturnsRefreshSummary()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        await factory.WithDbAsync(async db =>
        {
            db.MatchResults.AddRange(
                new MatchResult { UserId = alice.Id, OpportunityId = 1, Score = 1, AnalysisJson = "{}" },
                new MatchResult { UserId = bob.Id, OpportunityId = 1, Score = 99, AnalysisJson = "{}" });
            await db.SaveChangesAsync();
        });
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await aliceClient.PostAsync($"{Url}/refresh", null);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var rows = await factory.WithDbAsync(async db => await db.MatchResults
            .Where(m => m.OpportunityId == 1)
            .ToListAsync());
        var aliceRow = Assert.Single(rows, row => row.UserId == alice.Id);
        var bobRow = Assert.Single(rows, row => row.UserId == bob.Id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(6, body.GetProperty("refreshedCount").GetInt32());
        Assert.True(body.TryGetProperty("refreshedAt", out _));
        Assert.NotEqual(1, aliceRow.Score);
        Assert.Equal(99, bobRow.Score);
    }

    [Theory]
    [InlineData("?page=0", "page")]
    [InlineData("?pageSize=101", "pageSize")]
    [InlineData("?page=2147483647&pageSize=100", "page")]
    public async Task Matching_InvalidPaginationReturnsFieldErrors(string query, string field)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}{query}");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty(field, out _));
    }
}
