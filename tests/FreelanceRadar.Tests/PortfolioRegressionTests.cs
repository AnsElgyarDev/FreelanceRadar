using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace FreelanceRadar.Tests;

public sealed class PortfolioRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string Url = "/api/profile/me/portfolios";

    [Fact]
    public async Task Portfolio_EndpointsRequireAuthentication()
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
    public async Task Portfolio_EmptyListReturnsPaginatedResponse()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}?page=1&pageSize=10");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(JsonValueKind.Array, body.GetProperty("items").ValueKind);
        Assert.Empty(body.GetProperty("items").EnumerateArray());
        Assert.Equal(1, body.GetProperty("page").GetInt32());
        Assert.Equal(10, body.GetProperty("pageSize").GetInt32());
        Assert.Equal(0, body.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, body.GetProperty("totalPages").GetInt32());
        Assert.False(body.GetProperty("hasNextPage").GetBoolean());
        Assert.False(body.GetProperty("hasPreviousPage").GetBoolean());
    }

    [Theory]
    [InlineData("page=0", "page")]
    [InlineData("pageSize=0", "pageSize")]
    [InlineData("pageSize=101", "pageSize")]
    public async Task Portfolio_ListRejectsInvalidPagination(string query, string errorField)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}?{query}");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty(errorField, out _));
    }

    [Fact]
    public async Task Portfolio_CreateUsesSpecFieldsAndReturnsSpecResponseShape()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PostAsJsonAsync(Url, Request(
            ("projectName", "Regression Store API"),
            ("description", "Synthetic portfolio project."),
            ("technologies", "ASP.NET Core, SQL Server"),
            ("projectUrl", "https://example.test/project"),
            ("role", "Backend Developer")));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(body.GetProperty("id").GetInt32() > 0);
        Assert.Equal("Regression Store API", body.GetProperty("projectName").GetString());
        Assert.Equal("Synthetic portfolio project.", body.GetProperty("description").GetString());
        Assert.Equal("ASP.NET Core, SQL Server", body.GetProperty("technologies").GetString());
        Assert.Equal("https://example.test/project", body.GetProperty("projectUrl").GetString());
        Assert.Equal("Backend Developer", body.GetProperty("role").GetString());
        Assert.True(body.TryGetProperty("createdAt", out _));
        Assert.True(body.TryGetProperty("updatedAt", out _));
    }

    [Fact]
    public async Task Portfolio_CreateRejectsInvalidProjectUrlWithFieldError()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PostAsJsonAsync(Url, Request(("projectUrl", "not a URL")));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty("projectUrl", out _));
    }

    [Fact]
    public async Task Portfolio_UpdateUsesSpecProjectNameAndReturnsUpdatedRecord()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var id = await CreateAsync(alice.Id, "Original project");

        var response = await client.PutAsJsonAsync($"{Url}/{id}", Request(
            ("projectName", "Updated project"),
            ("description", "Updated synthetic description."),
            ("technologies", "ASP.NET Core"),
            ("projectUrl", "https://example.test/updated"),
            ("role", "Lead Developer")));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(id, body.GetProperty("id").GetInt32());
        Assert.Equal("Updated project", body.GetProperty("projectName").GetString());
        Assert.Equal("Updated synthetic description.", body.GetProperty("description").GetString());
        Assert.Equal("ASP.NET Core", body.GetProperty("technologies").GetString());
        Assert.Equal("https://example.test/updated", body.GetProperty("projectUrl").GetString());
        Assert.Equal("Lead Developer", body.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Portfolio_ListIncludesOnlyOwnersRecordsAndUsesPagination()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);
        var aliceIds = new List<int>();
        for (var index = 0; index < 12; index++)
            aliceIds.Add(await CreateAsync(alice.Id, $"Alice project {index}"));
        var bobId = await CreateAsync(bob.Id, "Bob private project");

        var firstResponse = await aliceClient.GetAsync($"{Url}?page=1&pageSize=10");
        var secondResponse = await aliceClient.GetAsync($"{Url}?page=2&pageSize=10");
        var bobResponse = await bobClient.GetAsync($"{Url}?page=1&pageSize=10");
        var first = await firstResponse.Content.ReadFromJsonAsync<JsonElement>();
        var second = await secondResponse.Content.ReadFromJsonAsync<JsonElement>();
        var bobBody = await bobResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, bobResponse.StatusCode);
        Assert.Equal(10, first.GetProperty("items").GetArrayLength());
        Assert.Equal(2, second.GetProperty("items").GetArrayLength());
        Assert.Equal(12, first.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, first.GetProperty("totalPages").GetInt32());
        Assert.True(first.GetProperty("hasNextPage").GetBoolean());
        Assert.False(first.GetProperty("hasPreviousPage").GetBoolean());
        Assert.False(second.GetProperty("hasNextPage").GetBoolean());
        Assert.True(second.GetProperty("hasPreviousPage").GetBoolean());
        Assert.Equal(1, bobBody.GetProperty("items").GetArrayLength());
        Assert.Equal(bobId, bobBody.GetProperty("items")[0].GetProperty("id").GetInt32());
        Assert.DoesNotContain(bobId, aliceIds);
    }

    [Fact]
    public async Task Portfolio_OtherUsersIdCannotBeUpdatedOrDeleted()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);
        var id = await CreateAsync(alice.Id, "Alice original project");

        var update = await bobClient.PutAsJsonAsync($"{Url}/{id}", Request(("projectName", "Bob changed it")));
        var delete = await bobClient.DeleteAsync($"{Url}/{id}");
        var aliceListResponse = await aliceClient.GetAsync($"{Url}?page=1&pageSize=10");
        var aliceList = await aliceListResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal(HttpStatusCode.OK, aliceListResponse.StatusCode);
        Assert.Equal(1, aliceList.GetProperty("items").GetArrayLength());
        Assert.Equal("Alice original project", aliceList.GetProperty("items")[0]
            .GetProperty("projectName").GetString());
    }

    [Fact]
    public async Task Portfolio_UpdateAndDeleteUnknownIdsReturnNotFound()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var update = await client.PutAsJsonAsync($"{Url}/999999", Request());
        var delete = await client.DeleteAsync($"{Url}/999999");

        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }

    [Fact]
    public async Task Portfolio_DeleteOwnedProjectReturnsNoContentAndThenNotFound()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var id = await CreateAsync(alice.Id, "Delete this project");

        var delete = await client.DeleteAsync($"{Url}/{id}");
        var deleteAgain = await client.DeleteAsync($"{Url}/{id}");
        var listResponse = await client.GetAsync($"{Url}?page=1&pageSize=10");
        var list = await listResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteAgain.StatusCode);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        Assert.Empty(list.GetProperty("items").EnumerateArray());
    }

    private Task<int> CreateAsync(Guid userId, string projectName) =>
        factory.WithDbAsync(async db =>
        {
            var portfolio = new FreelanceRadar.Models.Portfolio
            {
                UserId = userId,
                ProjectName = projectName,
                Description = "Synthetic portfolio description.",
                Technologies = "ASP.NET Core",
                ProjectUrl = "https://example.test/project",
                Role = "Backend Developer"
            };
            db.Portfolios.Add(portfolio);
            await db.SaveChangesAsync();
            return portfolio.Id;
        });

    private static Dictionary<string, object?> Request(params (string Key, object? Value)[] overrides)
    {
        var request = new Dictionary<string, object?>
        {
            ["projectName"] = "Regression Store API",
            ["description"] = "Synthetic portfolio description.",
            ["technologies"] = "ASP.NET Core",
            ["projectUrl"] = "https://example.test/project",
            ["role"] = "Backend Developer"
        };
        foreach (var (key, value) in overrides)
            request[key] = value;
        return request;
    }
}
