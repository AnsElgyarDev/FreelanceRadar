using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace FreelanceRadar.Tests;

public sealed class ExperienceRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string Url = "/api/profile/me/experiences";

    [Fact]
    public async Task Experience_EndpointsRequireAuthentication()
    {
        using var client = factory.CreateClient();

        var list = await client.GetAsync(Url);
        var create = await client.PostAsJsonAsync(Url, Request());
        var update = await client.PutAsJsonAsync($"{Url}/1", Request());
        var delete = await client.DeleteAsync($"{Url}/1");

        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, create.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, update.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, delete.StatusCode);
    }

    [Fact]
    public async Task Experience_ListWithoutRecordsReturnsEmptyArray()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync(Url);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(JsonValueKind.Array, body.GetProperty("items").ValueKind);
        Assert.Empty(body.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Experience_CreateUsingSpecFieldNames_ReturnsCreatedSpecShape()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PostAsJsonAsync(Url, new
        {
            jobTitle = "Backend Developer",
            companyOrClient = "Tech Solutions",
            startDate = "2022-01-01",
            endDate = "2023-01-01",
            description = "Built APIs."
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Backend Developer", body.GetProperty("jobTitle").GetString());
        Assert.Equal("Tech Solutions", body.GetProperty("companyOrClient").GetString());
    }

    [Fact]
    public async Task Experience_CreateCurrentAndPastRecords_ListOnlyOwnersNewestFirst()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);

        var pastResponse = await aliceClient.PostAsJsonAsync(Url, Request(
            ("jobTitle", "Past role"),
            ("companyOrClient", "Past employer"),
            ("startDate", "2018-01-01"),
            ("endDate", "2020-01-01")));
        var currentResponse = await aliceClient.PostAsJsonAsync(Url, Request(
            ("jobTitle", "Current role"),
            ("companyOrClient", null),
            ("startDate", "2024-01-01"),
            ("endDate", null),
            ("description", null)));
        var bobCreate = await bobClient.PostAsJsonAsync(Url, Request(("jobTitle", "Bob role")));
        var past = await pastResponse.Content.ReadFromJsonAsync<JsonElement>();
        var current = await currentResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, pastResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, currentResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, bobCreate.StatusCode);
        Assert.Equal("Current role", current.GetProperty("jobTitle").GetString());
        Assert.Equal(JsonValueKind.Null, current.GetProperty("endDate").ValueKind);
        Assert.Equal(JsonValueKind.Null, current.GetProperty("companyOrClient").ValueKind);
        Assert.Equal(JsonValueKind.Null, current.GetProperty("description").ValueKind);

        var aliceListResponse = await aliceClient.GetAsync(Url);
        var bobListResponse = await bobClient.GetAsync(Url);
        var aliceList = await aliceListResponse.Content.ReadFromJsonAsync<JsonElement>();
        var bobList = await bobListResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, aliceListResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, bobListResponse.StatusCode);
        Assert.Equal(2, aliceList.GetProperty("items").GetArrayLength());
        Assert.Equal("Current role", aliceList.GetProperty("items")[0].GetProperty("jobTitle").GetString());
        Assert.Equal("Past role", aliceList.GetProperty("items")[1].GetProperty("jobTitle").GetString());
        Assert.Equal(1, bobList.GetProperty("items").GetArrayLength());
        Assert.Equal("Bob role", bobList.GetProperty("items")[0].GetProperty("jobTitle").GetString());
    }

    [Fact]
    public async Task Experience_UpdateChangesOwnedRecordAndAllowsNullEndDate()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var create = await client.PostAsJsonAsync(Url, Request(("endDate", "2023-01-01")));
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt32();

        var update = await client.PutAsJsonAsync($"{Url}/{id}", Request(
            ("jobTitle", "Updated role"),
            ("companyOrClient", null),
            ("startDate", "2020-02-02"),
            ("endDate", null),
            ("description", null)));
        var body = await update.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Equal(id, body.GetProperty("id").GetInt32());
        Assert.Equal("Updated role", body.GetProperty("jobTitle").GetString());
        Assert.Equal("2020-02-02", body.GetProperty("startDate").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("endDate").ValueKind);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("companyOrClient").ValueKind);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("description").ValueKind);
    }

    [Fact]
    public async Task Experience_OtherUsersIdReturnsNotFoundAndDoesNotMutateOrDelete()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);
        var create = await aliceClient.PostAsJsonAsync(Url, Request(("jobTitle", "Alice original")));
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt32();

        var update = await bobClient.PutAsJsonAsync($"{Url}/{id}", Request(("jobTitle", "Bob changed")));
        var delete = await bobClient.DeleteAsync($"{Url}/{id}");
        var aliceListResponse = await aliceClient.GetAsync(Url);
        var aliceList = await aliceListResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal(HttpStatusCode.OK, aliceListResponse.StatusCode);
        Assert.Equal(1, aliceList.GetProperty("items").GetArrayLength());
        Assert.Equal("Alice original", aliceList.GetProperty("items")[0].GetProperty("jobTitle").GetString());
    }

    [Fact]
    public async Task Experience_UpdateInvalidDateRangeReturnsFieldErrorWithoutMutation()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var create = await client.PostAsJsonAsync(Url, Request(("jobTitle", "Original role")));
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt32();

        var update = await client.PutAsJsonAsync($"{Url}/{id}", Request(
            ("jobTitle", "Changed role"),
            ("startDate", "2022-06-01"),
            ("endDate", "2022-05-31")));
        var error = await update.Content.ReadFromJsonAsync<JsonElement>();
        var listResponse = await client.GetAsync(Url);
        var list = await listResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
        Assert.True(error.GetProperty("errors").TryGetProperty("endDate", out _));
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        Assert.Equal("Original role", list.GetProperty("items")[0].GetProperty("jobTitle").GetString());
    }

    [Fact]
    public async Task Experience_UpdateAndDeleteUnknownIdReturnNotFound()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var update = await client.PutAsJsonAsync($"{Url}/999999", Request());
        var delete = await client.DeleteAsync($"{Url}/999999");

        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }

    [Fact]
    public async Task Experience_DeleteOwnedRecordReturnsNoContentAndThenNotFound()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var create = await client.PostAsJsonAsync(Url, Request());
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt32();

        var delete = await client.DeleteAsync($"{Url}/{id}");
        var deleteAgain = await client.DeleteAsync($"{Url}/{id}");
        var listResponse = await client.GetAsync(Url);
        var list = await listResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteAgain.StatusCode);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        Assert.Empty(list.GetProperty("items").EnumerateArray());
    }

    [Theory]
    [InlineData("jobTitle", 151)]
    [InlineData("companyOrClient", 151)]
    [InlineData("description", 2001)]
    public async Task Experience_CreateTextOverMaximumReturnsFieldError(string field, int length)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var request = Request((field, new string('x', length)));

        var response = await client.PostAsJsonAsync(Url, request);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Theory]
    [InlineData("missing-title")]
    [InlineData("blank-title")]
    [InlineData("missing-start-date")]
    [InlineData("end-before-start")]
    public async Task Experience_CreateInvalidRequiredFieldsOrDateRangeReturnsFieldError(string scenario)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var request = scenario switch
        {
            "missing-title" => Request(("jobTitle", null)),
            "blank-title" => Request(("jobTitle", "   ")),
            "missing-start-date" => Request(("startDate", null)),
            "end-before-start" => Request(("startDate", "2022-06-01"), ("endDate", "2022-05-31")),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario), scenario, null)
        };
        var expectedField = scenario switch
        {
            "missing-title" or "blank-title" => "jobTitle",
            "missing-start-date" => "startDate",
            _ => "endDate"
        };

        var response = await client.PostAsJsonAsync(Url, request);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty(expectedField, out _));
    }

    [Theory]
    [InlineData("startDate")]
    [InlineData("endDate")]
    public async Task Experience_CreateMalformedDateReturnsBadRequest(string field)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var response = await client.PostAsJsonAsync(Url, Request((field, "not-a-date")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Experience_CreateBoundaryLengthsAndEndDateEqualToStartAreAccepted()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var response = await client.PostAsJsonAsync(Url, Request(
            ("jobTitle", new string('t', 150)),
            ("companyOrClient", new string('c', 150)),
            ("startDate", "2022-06-01"),
            ("endDate", "2022-06-01"),
            ("description", new string('d', 2000))));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(new string('t', 150), body.GetProperty("jobTitle").GetString());
        Assert.Equal(new string('c', 150), body.GetProperty("companyOrClient").GetString());
        Assert.Equal("2022-06-01", body.GetProperty("endDate").GetString());
        Assert.Equal(new string('d', 2000), body.GetProperty("description").GetString());
    }

    [Fact]
    public async Task Experience_MaximumFiftyIsPerUser()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);

        for (var index = 0; index < 50; index++)
        {
            var response = await aliceClient.PostAsJsonAsync(Url, Request(("jobTitle", $"Alice role {index}")));
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        var aliceOverLimit = await aliceClient.PostAsJsonAsync(Url, Request(("jobTitle", "Alice role over limit")));
        var limitError = await aliceOverLimit.Content.ReadFromJsonAsync<JsonElement>();
        var bobCreate = await bobClient.PostAsJsonAsync(Url, Request(("jobTitle", "Bob role")));

        Assert.Equal(HttpStatusCode.BadRequest, aliceOverLimit.StatusCode);
        Assert.True(limitError.GetProperty("errors").TryGetProperty("experiences", out _));
        Assert.Equal(HttpStatusCode.Created, bobCreate.StatusCode);
    }

    private static Dictionary<string, object?> Request(params (string Key, object? Value)[] overrides)
    {
        var request = new Dictionary<string, object?>
        {
            ["jobTitle"] = "Backend Developer",
            ["companyOrClient"] = "Tech Solutions",
            ["startDate"] = "2022-01-01",
            ["endDate"] = null,
            ["description"] = "Built APIs."
        };
        foreach (var (key, value) in overrides)
            request[key] = value;
        return request;
    }
}
