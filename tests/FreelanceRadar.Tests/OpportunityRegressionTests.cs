using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FreelanceRadar.Models;

namespace FreelanceRadar.Tests;

public sealed class OpportunityRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string Url = "/api/opportunities";

    [Fact]
    public async Task Opportunities_EndpointsRequireAuthentication()
    {
        using var client = factory.CreateClient();
        var responses = new[]
        {
            await client.GetAsync(Url),
            await client.GetAsync($"{Url}/recommended"),
            await client.GetAsync($"{Url}/new"),
            await client.GetAsync($"{Url}/stats"),
            await client.GetAsync($"{Url}/1"),
            await client.GetAsync($"{Url}/1/skills"),
            await client.GetAsync($"{Url}/1/source")
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
    }

    [Fact]
    public async Task Opportunities_ListReturnsSpecFieldsAndPaginationMetadata()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}?page=1&pageSize=2");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var secondPageResponse = await client.GetAsync($"{Url}?page=2&pageSize=2");
        var secondPage = await secondPageResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            ["hasNextPage", "hasPreviousPage", "items", "page", "pageSize", "totalCount", "totalPages"],
            body.EnumerateObject().Select(property => property.Name).OrderBy(name => name).ToArray());
        Assert.Equal(1, body.GetProperty("page").GetInt32());
        Assert.Equal(2, body.GetProperty("pageSize").GetInt32());
        Assert.Equal(6, body.GetProperty("totalCount").GetInt32());
        Assert.Equal(3, body.GetProperty("totalPages").GetInt32());
        Assert.True(body.GetProperty("hasNextPage").GetBoolean());
        Assert.False(body.GetProperty("hasPreviousPage").GetBoolean());

        var items = body.GetProperty("items");
        Assert.Equal(2, items.GetArrayLength());
        Assert.Equal(6, items[0].GetProperty("id").GetInt32());
        Assert.Equal(5, items[1].GetProperty("id").GetInt32());
        Assert.Equal(HttpStatusCode.OK, secondPageResponse.StatusCode);
        Assert.Equal(4, secondPage.GetProperty("items")[0].GetProperty("id").GetInt32());
        Assert.True(secondPage.GetProperty("hasNextPage").GetBoolean());
        Assert.True(secondPage.GetProperty("hasPreviousPage").GetBoolean());
        Assert.Equal(
            [
                "budgetMax", "budgetMin", "budgetType", "categoryId", "categoryName", "clientId", "clientName",
                "collectedAt", "currency", "dataStatus", "experienceLevel", "externalOpportunityId", "id",
                "isActive", "lastUpdatedAt", "platformId", "platformName", "platformSlug", "projectUrl",
                "publishedAt", "sourceType", "title"
            ],
            items[0].EnumerateObject().Select(property => property.Name).OrderBy(name => name).ToArray());
    }

    [Theory]
    [InlineData("?page=0", "page")]
    [InlineData("?pageSize=0", "pageSize")]
    [InlineData("?pageSize=101", "pageSize")]
    [InlineData("?page=2147483647&pageSize=100", "page")]
    [InlineData("?sort=unsupported", "sort")]
    [InlineData("?skillId=0", "skillId")]
    [InlineData("?categoryId=0", "categoryId")]
    [InlineData("?platformId=0", "platformId")]
    public async Task Opportunities_InvalidListParametersReturnFieldErrors(string query, string field)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}{query}");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Theory]
    [InlineData("/recommended?page=2147483647&pageSize=100")]
    [InlineData("/new?page=2147483647&pageSize=100")]
    [InlineData("/1/skills?page=2147483647&pageSize=100")]
    public async Task Opportunities_OtherListsRejectPaginationOverflow(string route)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}{route}");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty("page", out _));
    }

    [Fact]
    public async Task Opportunities_SearchFiltersAndSortingUseSeededRecords()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var search = await client.GetFromJsonAsync<JsonElement>($"{Url}?search=ASP.NET");
        var bySkill = await client.GetFromJsonAsync<JsonElement>($"{Url}?skillId=3");
        var byPlatform = await client.GetFromJsonAsync<JsonElement>($"{Url}?platformId=2");
        var byCategory = await client.GetFromJsonAsync<JsonElement>($"{Url}?categoryId=3");
        var hourlySenior = await client.GetFromJsonAsync<JsonElement>($"{Url}?budgetType=Hourly&experienceLevel=Senior");
        var byDate = await client.GetFromJsonAsync<JsonElement>($"{Url}?publishedFrom=2026-11-25T00%3A00%3A00Z");
        var sorted = await client.GetFromJsonAsync<JsonElement>($"{Url}?sort=title");

        Assert.Equal(1, search.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, search.GetProperty("items")[0].GetProperty("id").GetInt32());
        Assert.Equal(1, bySkill.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, bySkill.GetProperty("items")[0].GetProperty("id").GetInt32());
        Assert.Equal(2, byPlatform.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, byCategory.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, hourlySenior.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, byDate.GetProperty("totalCount").GetInt32());
        Assert.Equal(6, byDate.GetProperty("items")[0].GetProperty("id").GetInt32());
        Assert.Equal("Azure Deployment Automation", sorted.GetProperty("items")[0].GetProperty("title").GetString());
    }

    [Fact]
    public async Task Opportunities_FilterValidationRejectsInvalidRangesAndEnums()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var responses = new[]
        {
            (await client.GetAsync($"{Url}?budgetMin=200&budgetMax=100"), "budgetMin"),
            (await client.GetAsync($"{Url}?budgetType=Unknown"), "budgetType"),
            (await client.GetAsync($"{Url}?experienceLevel=Unknown"), "experienceLevel"),
            (await client.GetAsync($"{Url}?currency=US"), "currency"),
            (await client.GetAsync($"{Url}?publishedFrom=2026-12-01T00%3A00%3A00Z&publishedTo=2026-11-01T00%3A00%3A00Z"), "publishedFrom"),
            (await client.GetAsync($"{Url}?matchScoreMin=-1"), "matchScoreMin"),
            (await client.GetAsync($"{Url}?matchScoreMax=101"), "matchScoreMax"),
            (await client.GetAsync($"{Url}?matchScoreMin=80&matchScoreMax=20"), "matchScoreMin")
        };

        foreach (var (response, field) in responses)
        {
            using (response)
            {
                var body = await response.Content.ReadFromJsonAsync<JsonElement>();
                Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.True(body.GetProperty("errors").TryGetProperty(field, out _));
            }
        }
    }

    [Fact]
    public async Task Opportunities_MatchScoreRangeUsesOnlyTheAuthenticatedUsersScores()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        await factory.WithDbAsync(async db =>
        {
            db.MatchResults.AddRange(
                new MatchResult { UserId = alice.Id, OpportunityId = 1, Score = 85, AnalysisJson = "{}" },
                new MatchResult { UserId = alice.Id, OpportunityId = 2, Score = 30, AnalysisJson = "{}" },
                new MatchResult { UserId = bob.Id, OpportunityId = 1, Score = 20, AnalysisJson = "{}" });
            await db.SaveChangesAsync();
        });
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);

        var aliceResults = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}?matchScoreMin=80&matchScoreMax=90");
        var bobResults = await bobClient.GetFromJsonAsync<JsonElement>($"{Url}?matchScoreMin=80&matchScoreMax=90");

        Assert.Equal(1, aliceResults.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, aliceResults.GetProperty("items")[0].GetProperty("id").GetInt32());
        Assert.Equal(0, bobResults.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Opportunities_RecommendedNewAndStatsReturnTheirDocumentedShapes()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var recommendedResponse = await client.GetAsync($"{Url}/recommended?pageSize=2");
        var recommended = await recommendedResponse.Content.ReadFromJsonAsync<JsonElement>();
        var newResponse = await client.GetAsync($"{Url}/new?pageSize=2");
        var newItems = await newResponse.Content.ReadFromJsonAsync<JsonElement>();
        var statsResponse = await client.GetAsync($"{Url}/stats");
        var stats = await statsResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, recommendedResponse.StatusCode);
        Assert.Equal(2, recommended.GetProperty("items").GetArrayLength());
        Assert.Equal(6, recommended.GetProperty("totalCount").GetInt32());
        Assert.Equal(3, recommended.GetProperty("totalPages").GetInt32());
        Assert.True(recommended.GetProperty("hasNextPage").GetBoolean());
        Assert.False(recommended.GetProperty("hasPreviousPage").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, newResponse.StatusCode);
        Assert.Equal(JsonValueKind.Array, newItems.GetProperty("items").ValueKind);
        Assert.Equal(1, newItems.GetProperty("page").GetInt32());
        Assert.Equal(2, newItems.GetProperty("pageSize").GetInt32());
        Assert.True(newItems.TryGetProperty("totalCount", out _));
        Assert.True(newItems.TryGetProperty("totalPages", out _));
        Assert.True(newItems.TryGetProperty("hasNextPage", out _));
        Assert.True(newItems.TryGetProperty("hasPreviousPage", out _));
        Assert.Equal(HttpStatusCode.OK, statsResponse.StatusCode);
        Assert.Equal(6, stats.GetProperty("totalActive").GetInt32());
        Assert.True(stats.TryGetProperty("publishedLast7Days", out _));
        Assert.True(stats.TryGetProperty("byPlatform", out _));
        Assert.True(stats.TryGetProperty("byCategory", out _));
    }

    [Fact]
    public async Task Opportunities_DetailsSkillsAndSourceReturnDocumentedShapesAndMissingIdsAreNotFound()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var detailResponse = await client.GetAsync($"{Url}/1");
        var detail = await detailResponse.Content.ReadFromJsonAsync<JsonElement>();
        var skillsResponse = await client.GetAsync($"{Url}/1/skills");
        var skills = await skillsResponse.Content.ReadFromJsonAsync<JsonElement>();
        var sourceResponse = await client.GetAsync($"{Url}/1/source");
        var source = await sourceResponse.Content.ReadFromJsonAsync<JsonElement>();
        var missingDetail = await client.GetAsync($"{Url}/99999");
        var missingSkills = await client.GetAsync($"{Url}/99999/skills");
        var missingSource = await client.GetAsync($"{Url}/99999/source");

        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        Assert.Equal("Build ASP.NET Core API", detail.GetProperty("title").GetString());
        Assert.Equal("Demo", detail.GetProperty("sourceType").GetString());
        Assert.True(detail.TryGetProperty("description", out _));
        Assert.True(detail.TryGetProperty("skills", out _));

        Assert.Equal(HttpStatusCode.OK, skillsResponse.StatusCode);
        Assert.Equal(2, skills.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, skills.GetProperty("totalPages").GetInt32());
        Assert.False(skills.GetProperty("hasNextPage").GetBoolean());
        Assert.False(skills.GetProperty("hasPreviousPage").GetBoolean());
        Assert.Equal("ASP.NET Core", skills.GetProperty("items")[0].GetProperty("name").GetString());
        Assert.Equal(HttpStatusCode.OK, sourceResponse.StatusCode);
        Assert.Equal("Demo", source.GetProperty("sourceType").GetString());
        Assert.False(source.GetProperty("isOfficialPlatformData").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, missingDetail.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingSkills.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingSource.StatusCode);
    }
}
