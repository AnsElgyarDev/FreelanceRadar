using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace FreelanceRadar.Tests;

public sealed class ApplicationRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string Url = "/api/applications";

    [Fact]
    public async Task Applications_EndpointsRequireAuthentication()
    {
        using var client = factory.CreateClient();
        var responses = new[]
        {
            await client.GetAsync(Url),
            await client.PostAsJsonAsync(Url, OpportunityRequest(1)),
            await client.PostAsJsonAsync($"{Url}/manual", ManualRequest()),
            await client.GetAsync($"{Url}/stats"),
            await client.GetAsync($"{Url}/1"),
            await client.PutAsJsonAsync($"{Url}/1/status", new { status = "Accepted" }),
            await client.PutAsJsonAsync($"{Url}/1/notes", new { notes = "note" }),
            await client.DeleteAsync($"{Url}/1")
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
    }

    [Fact]
    public async Task Applications_CreateSnapshotsOpportunityAndRejectsDuplicate()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var create = await client.PostAsJsonAsync(Url, OpportunityRequest(1, "Accepted"));
        var body = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetInt32();
        var get = await client.GetAsync($"{Url}/{id}");
        var detail = await get.Content.ReadFromJsonAsync<JsonElement>();
        var duplicate = await client.PostAsJsonAsync(Url, OpportunityRequest(1));
        var conflict = await duplicate.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal(1, body.GetProperty("opportunityId").GetInt32());
        Assert.Equal("Build ASP.NET Core API", body.GetProperty("projectTitle").GetString());
        Assert.Equal("SubmittedThroughFreelanceRadar", body.GetProperty("sourceType").GetString());
        Assert.Equal("Manual", body.GetProperty("statusSource").GetString());
        Assert.Equal("Accepted", body.GetProperty("status").GetString());
        Assert.Equal("Proposal for the API project.", body.GetProperty("submittedProposal").GetString());
        Assert.True(body.TryGetProperty("createdAt", out _));
        Assert.True(body.TryGetProperty("updatedAt", out _));

        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal(body.GetProperty("projectTitle").GetString(), detail.GetProperty("projectTitle").GetString());
        Assert.Equal(body.GetProperty("submittedProposal").GetString(), detail.GetProperty("submittedProposal").GetString());
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("An application for this opportunity already exists.", conflict.GetProperty("title").GetString());
    }

    [Theory]
    [InlineData(0, HttpStatusCode.BadRequest)]
    [InlineData(-1, HttpStatusCode.BadRequest)]
    [InlineData(99999, HttpStatusCode.NotFound)]
    public async Task Applications_InvalidOrMissingOpportunityReturnsSpecStatus(int opportunityId, HttpStatusCode expected)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PostAsJsonAsync(Url, OpportunityRequest(opportunityId));

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.BadRequest)
        {
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(body.GetProperty("errors").TryGetProperty("opportunityId", out _));
        }
    }

    [Fact]
    public async Task Applications_InvalidStatusAndOverlongProposalReturnValidationErrors()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var invalidStatus = await client.PostAsJsonAsync(Url, OpportunityRequest(1, "Unknown"));
        var statusBody = await invalidStatus.Content.ReadFromJsonAsync<JsonElement>();
        var longProposal = await client.PostAsJsonAsync(Url, new
        {
            opportunityId = 2,
            submittedProposal = new string('x', 10001),
            notes = "valid"
        });
        var proposalBody = await longProposal.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, invalidStatus.StatusCode);
        Assert.True(statusBody.GetProperty("errors").TryGetProperty("status", out _));
        Assert.Equal(HttpStatusCode.BadRequest, longProposal.StatusCode);
        Assert.True(proposalBody.GetProperty("errors").TryGetProperty("submittedProposal", out _));
    }

    [Fact]
    public async Task Applications_ManualEntryCanBeCreatedWithoutOpportunityAndKeepsExactSnapshots()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PostAsJsonAsync($"{Url}/manual", ManualRequest());
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetInt32();
        var get = await client.GetFromJsonAsync<JsonElement>($"{Url}/{id}");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("opportunityId").ValueKind);
        Assert.Equal(2, body.GetProperty("platformId").GetInt32());
        Assert.Equal("ExternalManualEntry", body.GetProperty("sourceType").GetString());
        Assert.Equal("Client-entered project", body.GetProperty("projectTitle").GetString());
        Assert.Equal("Exact submitted proposal text.", body.GetProperty("submittedProposal").GetString());
        Assert.Equal("Rejected", body.GetProperty("status").GetString());
        Assert.Equal("Manual", body.GetProperty("statusSource").GetString());
        Assert.Equal("Client-entered project", get.GetProperty("projectTitle").GetString());
        Assert.Equal("https://example.test/project", get.GetProperty("projectUrl").GetString());
    }

    [Fact]
    public async Task Applications_ManualEntryValidatesRequiredFieldsRangesAndPlatform()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var invalidRequired = await client.PostAsJsonAsync($"{Url}/manual", new { });
        var requiredBody = await invalidRequired.Content.ReadFromJsonAsync<JsonElement>();
        var missingBudget = await client.PostAsJsonAsync($"{Url}/manual", ManualRequest(budgetMin: null, budgetMax: null));
        var missingBudgetBody = await missingBudget.Content.ReadFromJsonAsync<JsonElement>();
        var badBudget = await client.PostAsJsonAsync($"{Url}/manual", ManualRequest(budgetMin: 300, budgetMax: 100));
        var budgetBody = await badBudget.Content.ReadFromJsonAsync<JsonElement>();
        var badUrl = await client.PostAsJsonAsync($"{Url}/manual", ManualRequest(projectUrl: "file:///local"));
        var urlBody = await badUrl.Content.ReadFromJsonAsync<JsonElement>();
        var unknownPlatform = await client.PostAsJsonAsync($"{Url}/manual", ManualRequest(platformId: 99999));
        var unknownPlatformBody = await unknownPlatform.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, invalidRequired.StatusCode);
        Assert.True(requiredBody.GetProperty("errors").TryGetProperty("projectTitle", out _));
        Assert.True(requiredBody.GetProperty("errors").TryGetProperty("projectUrl", out _));
        Assert.True(requiredBody.GetProperty("errors").TryGetProperty("applicationDate", out _));
        Assert.True(requiredBody.GetProperty("errors").TryGetProperty("submittedProposal", out _));
        Assert.True(requiredBody.GetProperty("errors").TryGetProperty("status", out _));
        Assert.Equal(HttpStatusCode.BadRequest, missingBudget.StatusCode);
        Assert.True(missingBudgetBody.GetProperty("errors").TryGetProperty("budgetMin", out _));

        Assert.Equal(HttpStatusCode.BadRequest, badBudget.StatusCode);
        Assert.True(budgetBody.GetProperty("errors").TryGetProperty("budgetMin", out _));
        Assert.Equal(HttpStatusCode.BadRequest, badUrl.StatusCode);
        Assert.True(urlBody.GetProperty("errors").TryGetProperty("projectUrl", out _));
        Assert.Equal(HttpStatusCode.NotFound, unknownPlatform.StatusCode);
        Assert.True(unknownPlatformBody.TryGetProperty("title", out _));
    }

    [Fact]
    public async Task Applications_ListIsPaginatedFilteredSortedAndUserScoped()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);

        await aliceClient.PostAsJsonAsync(Url, OpportunityRequest(1, "Accepted", "2026-12-01T00:00:00Z"));
        await aliceClient.PostAsJsonAsync(Url, OpportunityRequest(2, "UnderReview", "2026-12-02T00:00:00Z"));
        await aliceClient.PostAsJsonAsync(Url, OpportunityRequest(3, "Rejected", "2026-12-03T00:00:00Z"));
        await bobClient.PostAsJsonAsync(Url, OpportunityRequest(4));

        var page = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}?page=1&pageSize=2");
        var secondPage = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}?page=2&pageSize=2");
        var search = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}?search=Build%20ASP.NET");
        var status = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}?status=Accepted");
        var platform = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}?platformId=2");
        var source = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}?sourceType=SubmittedThroughFreelanceRadar");
        var date = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}?applicationDateFrom=2026-12-02T00%3A00%3A00Z");
        var titleSort = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}?sort=title");
        var bobList = await bobClient.GetFromJsonAsync<JsonElement>(Url);

        Assert.Equal(3, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, page.GetProperty("items").GetArrayLength());
        Assert.Equal(2, page.GetProperty("totalPages").GetInt32());
        Assert.True(page.GetProperty("hasNextPage").GetBoolean());
        Assert.True(secondPage.GetProperty("hasPreviousPage").GetBoolean());
        Assert.False(secondPage.GetProperty("hasNextPage").GetBoolean());
        Assert.Equal(1, secondPage.GetProperty("items").GetArrayLength());
        Assert.Equal(1, search.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, status.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, platform.GetProperty("totalCount").GetInt32());
        Assert.Equal(3, source.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, date.GetProperty("totalCount").GetInt32());
        Assert.Equal("Build ASP.NET Core API", titleSort.GetProperty("items")[0].GetProperty("projectTitle").GetString());
        Assert.Equal(1, bobList.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData("?page=0", "page")]
    [InlineData("?pageSize=101", "pageSize")]
    [InlineData("?sort=unknown", "sort")]
    [InlineData("?status=unknown", "status")]
    [InlineData("?sourceType=unknown", "sourceType")]
    [InlineData("?platformId=0", "platformId")]
    public async Task Applications_InvalidListParametersReturnFieldErrors(string query, string field)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}{query}");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task Applications_StatusNotesAndStatisticsReflectOnlyOwnedRecords()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);

        var created = await aliceClient.PostAsJsonAsync(Url, OpportunityRequest(5));
        var createdBody = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = createdBody.GetProperty("id").GetInt32();
        await bobClient.PostAsJsonAsync(Url, OpportunityRequest(6));

        var statusUpdate = await aliceClient.PutAsJsonAsync($"{Url}/{id}/status", new { status = "Accepted" });
        var statusBody = await statusUpdate.Content.ReadFromJsonAsync<JsonElement>();
        var notesUpdate = await aliceClient.PutAsJsonAsync($"{Url}/{id}/notes", new { notes = "Follow up next week." });
        var notesBody = await notesUpdate.Content.ReadFromJsonAsync<JsonElement>();
        var stats = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}/stats");
        var bobGet = await bobClient.GetAsync($"{Url}/{id}");
        var bobStatus = await bobClient.PutAsJsonAsync($"{Url}/{id}/status", new { status = "Rejected" });
        var bobNotes = await bobClient.PutAsJsonAsync($"{Url}/{id}/notes", new { notes = "not mine" });
        var bobDelete = await bobClient.DeleteAsync($"{Url}/{id}");
        var aliceGet = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}/{id}");
        var invalidStatus = await aliceClient.PutAsJsonAsync($"{Url}/{id}/status", new { status = "Unknown" });
        var invalidStatusBody = await invalidStatus.Content.ReadFromJsonAsync<JsonElement>();
        var overlongNotes = await aliceClient.PutAsJsonAsync($"{Url}/{id}/notes", new { notes = new string('n', 2001) });
        var notesErrorBody = await overlongNotes.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.OK, statusUpdate.StatusCode);
        Assert.Equal("Accepted", statusBody.GetProperty("status").GetString());
        Assert.Equal("Manual", statusBody.GetProperty("statusSource").GetString());
        Assert.Equal(HttpStatusCode.OK, notesUpdate.StatusCode);
        Assert.Equal("Follow up next week.", notesBody.GetProperty("notes").GetString());
        Assert.Equal(1, stats.GetProperty("totalApplied").GetInt32());
        Assert.Equal(1, stats.GetProperty("accepted").GetInt32());
        Assert.Equal(0, stats.GetProperty("underReview").GetInt32());
        Assert.Equal(0, stats.GetProperty("rejected").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, bobGet.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, bobStatus.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, bobNotes.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, bobDelete.StatusCode);
        Assert.Equal("Accepted", aliceGet.GetProperty("status").GetString());
        Assert.Equal("Follow up next week.", aliceGet.GetProperty("notes").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, invalidStatus.StatusCode);
        Assert.True(invalidStatusBody.GetProperty("errors").TryGetProperty("status", out _));
        Assert.Equal(HttpStatusCode.BadRequest, overlongNotes.StatusCode);
        Assert.True(notesErrorBody.GetProperty("errors").TryGetProperty("notes", out _));
    }

    [Fact]
    public async Task Applications_MissingIdsReturnNotFoundAndDeleteReturnsNoContent()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var missing = await client.GetAsync($"{Url}/99999");
        var missingStatus = await client.PutAsJsonAsync($"{Url}/99999/status", new { status = "Accepted" });
        var missingNotes = await client.PutAsJsonAsync($"{Url}/99999/notes", new { notes = "note" });
        var missingDelete = await client.DeleteAsync($"{Url}/99999");
        var create = await client.PostAsJsonAsync(Url, OpportunityRequest(6));
        var body = await create.Content.ReadFromJsonAsync<JsonElement>();
        var delete = await client.DeleteAsync($"{Url}/{body.GetProperty("id").GetInt32()}");

        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingStatus.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingNotes.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingDelete.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }

    private static object OpportunityRequest(int opportunityId, string? status = null, string? applicationDate = null) => new
    {
        opportunityId,
        applicationDate = applicationDate ?? "2026-11-30T12:00:00Z",
        submittedProposal = "Proposal for the API project.",
        status,
        notes = "Regression note."
    };

    private static object ManualRequest(
        int platformId = 2,
        string? projectUrl = "https://example.test/project",
        decimal? budgetMin = 100,
        decimal? budgetMax = 200) => new
    {
        platformId,
        opportunityId = (int?)null,
        projectTitle = "Client-entered project",
        projectDescription = "A project entered by the user.",
        projectUrl,
        applicationDate = "2026-11-30T12:00:00Z",
        budgetMin,
        budgetMax,
        currency = "USD",
        budgetType = "Fixed",
        submittedProposal = "Exact submitted proposal text.",
        status = "Rejected",
        notes = "Client notes."
    };
}
