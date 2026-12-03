using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace FreelanceRadar.Tests;

public sealed class SavedOpportunityRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string Url = "/api/saved-opportunities";

    [Fact]
    public async Task SavedOpportunities_EndpointsRequireAuthentication()
    {
        using var client = factory.CreateClient();
        var responses = new[]
        {
            await client.GetAsync(Url),
            await client.PostAsJsonAsync(Url, new { opportunityId = 1 }),
            await client.GetAsync($"{Url}/1/status"),
            await client.DeleteAsync($"{Url}/1")
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
    }

    [Fact]
    public async Task SavedOpportunities_SaveListStatusAndRemoveFollowTheContract()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var save = await client.PostAsJsonAsync(Url, new { opportunityId = 1 });
        var saved = await save.Content.ReadFromJsonAsync<JsonElement>();
        var secondSave = await client.PostAsJsonAsync(Url, new { opportunityId = 2 });
        var status = await client.GetAsync($"{Url}/1/status");
        var statusBody = await status.Content.ReadFromJsonAsync<JsonElement>();
        var list = await client.GetAsync($"{Url}?page=1&pageSize=1");
        var listBody = await list.Content.ReadFromJsonAsync<JsonElement>();
        var secondPage = await client.GetFromJsonAsync<JsonElement>($"{Url}?page=2&pageSize=1");

        Assert.Equal(HttpStatusCode.Created, save.StatusCode);
        Assert.Equal(HttpStatusCode.Created, secondSave.StatusCode);
        Assert.Equal("/api/saved-opportunities/1/status", save.Headers.Location?.OriginalString);
        Assert.Equal(1, saved.GetProperty("opportunityId").GetInt32());
        Assert.True(saved.GetProperty("isSaved").GetBoolean());
        Assert.True(saved.GetProperty("isActive").GetBoolean());

        Assert.Equal(HttpStatusCode.OK, status.StatusCode);
        Assert.True(statusBody.GetProperty("isSaved").GetBoolean());
        Assert.True(statusBody.GetProperty("savedAt").ValueKind == JsonValueKind.String);
        Assert.True(statusBody.GetProperty("isActive").GetBoolean());

        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Equal(2, listBody.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, listBody.GetProperty("totalPages").GetInt32());
        Assert.True(listBody.GetProperty("hasNextPage").GetBoolean());
        Assert.False(listBody.GetProperty("hasPreviousPage").GetBoolean());
        Assert.Equal(1, listBody.GetProperty("items").GetArrayLength());
        var savedTitles = new[]
        {
            listBody.GetProperty("items")[0].GetProperty("opportunity").GetProperty("title").GetString(),
            secondPage.GetProperty("items")[0].GetProperty("opportunity").GetProperty("title").GetString()
        };
        Assert.Contains("Build ASP.NET Core API", savedTitles);
        Assert.Contains("React Dashboard Redesign", savedTitles);
        Assert.True(secondPage.GetProperty("hasPreviousPage").GetBoolean());
        Assert.False(secondPage.GetProperty("hasNextPage").GetBoolean());
        Assert.Equal(1, secondPage.GetProperty("items").GetArrayLength());

        var remove = await client.DeleteAsync($"{Url}/1");
        var afterRemove = await client.GetFromJsonAsync<JsonElement>($"{Url}/1/status");
        var removeSecond = await client.DeleteAsync($"{Url}/2");
        var emptyList = await client.GetFromJsonAsync<JsonElement>(Url);
        Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, removeSecond.StatusCode);
        Assert.False(afterRemove.GetProperty("isSaved").GetBoolean());
        Assert.Equal(0, emptyList.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task SavedOpportunities_DuplicateSaveReturnsConflict()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var first = await client.PostAsJsonAsync(Url, new { opportunityId = 2 });
        var duplicate = await client.PostAsJsonAsync(Url, new { opportunityId = 2 });
        var body = await duplicate.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("Opportunity already saved.", body.GetProperty("title").GetString());
    }

    [Theory]
    [InlineData(0, HttpStatusCode.BadRequest)]
    [InlineData(-1, HttpStatusCode.BadRequest)]
    [InlineData(99999, HttpStatusCode.NotFound)]
    public async Task SavedOpportunities_InvalidOrMissingOpportunityReturnsSpecStatus(int opportunityId, HttpStatusCode expected)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PostAsJsonAsync(Url, new { opportunityId });

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.BadRequest)
        {
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(body.GetProperty("errors").TryGetProperty("opportunityId", out _));
        }
    }

    [Theory]
    [InlineData("?page=0", "page")]
    [InlineData("?pageSize=0", "pageSize")]
    [InlineData("?pageSize=101", "pageSize")]
    public async Task SavedOpportunities_InvalidPaginationReturnsFieldErrors(string query, string field)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}{query}");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task SavedOpportunities_SaveStateIsPrivateAndForeignUnsaveReturnsNotFound()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);

        var save = await aliceClient.PostAsJsonAsync(Url, new { opportunityId = 3 });
        var aliceStatus = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}/3/status");
        var bobStatus = await bobClient.GetFromJsonAsync<JsonElement>($"{Url}/3/status");
        var bobList = await bobClient.GetFromJsonAsync<JsonElement>(Url);
        var bobRemove = await bobClient.DeleteAsync($"{Url}/3");
        var aliceList = await aliceClient.GetFromJsonAsync<JsonElement>(Url);

        Assert.Equal(HttpStatusCode.Created, save.StatusCode);
        Assert.True(aliceStatus.GetProperty("isSaved").GetBoolean());
        Assert.False(bobStatus.GetProperty("isSaved").GetBoolean());
        Assert.Equal(0, bobList.GetProperty("totalCount").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, bobRemove.StatusCode);
        Assert.Equal(1, aliceList.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task SavedOpportunities_StatusAndRemoveForUnknownOpportunityReturnNotFound()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var status = await client.GetAsync($"{Url}/99999/status");
        var remove = await client.DeleteAsync($"{Url}/99999");

        Assert.Equal(HttpStatusCode.NotFound, status.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, remove.StatusCode);
    }

    [Fact]
    public async Task SavedOpportunities_InactiveOpportunitiesCannotBeSavedButExistingSavesCanBeRemoved()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var existingSave = await client.PostAsJsonAsync(Url, new { opportunityId = 5 });

        await factory.WithDbAsync(async db =>
        {
            var inactive = await db.Opportunities.FindAsync(5);
            var unsavedInactive = await db.Opportunities.FindAsync(6);
            Assert.NotNull(inactive);
            Assert.NotNull(unsavedInactive);
            inactive!.IsActive = false;
            unsavedInactive!.IsActive = false;
            await db.SaveChangesAsync();
        });

        HttpResponseMessage? inactiveSave = null;
        HttpResponseMessage? statusResponse = null;
        HttpResponseMessage? removeResponse = null;
        HttpResponseMessage? detailResponse = null;
        try
        {
            inactiveSave = await client.PostAsJsonAsync(Url, new { opportunityId = 6 });
            statusResponse = await client.GetAsync($"{Url}/5/status");
            removeResponse = await client.DeleteAsync($"{Url}/5");
            detailResponse = await client.GetAsync("/api/opportunities/5");
        }
        finally
        {
            await factory.WithDbAsync(async db =>
            {
                var inactive = await db.Opportunities.FindAsync(5);
                var unsavedInactive = await db.Opportunities.FindAsync(6);
                if (inactive is not null && unsavedInactive is not null)
                {
                    inactive.IsActive = true;
                    unsavedInactive.IsActive = true;
                    await db.SaveChangesAsync();
                }
            });
        }

        var status = await statusResponse!.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.Created, existingSave.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inactiveSave!.StatusCode);
        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
        Assert.True(status.GetProperty("isSaved").GetBoolean());
        Assert.False(status.GetProperty("isActive").GetBoolean());
        Assert.Equal(HttpStatusCode.NoContent, removeResponse!.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, detailResponse!.StatusCode);
    }
}
