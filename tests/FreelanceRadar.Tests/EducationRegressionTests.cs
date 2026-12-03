using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FreelanceRadar.Models;
using Microsoft.EntityFrameworkCore;

namespace FreelanceRadar.Tests;

public sealed class EducationRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string Url = "/profile/me/educations";

    [Fact]
    public async Task Education_EndpointsRequireAuthentication()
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
    public async Task Education_EmptyListReturnsPaginatedResponse()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}?page=1&pageSize=10");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(response.IsSuccessStatusCode);
        Assert.Empty(body.GetProperty("items").EnumerateArray());
        Assert.Equal(1, body.GetProperty("page").GetInt32());
        Assert.Equal(10, body.GetProperty("pageSize").GetInt32());
        Assert.Equal(0, body.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, body.GetProperty("totalPages").GetInt32());
        Assert.False(body.GetProperty("hasNextPage").GetBoolean());
        Assert.False(body.GetProperty("hasPreviousPage").GetBoolean());
    }

    [Fact]
    public async Task Education_CreatePersistsSpecFieldsAndTimestamps()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PostAsJsonAsync(Url, Request());
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetInt32();
        var timestamps = await factory.WithDbAsync(db => db.Educations
            .Where(item => item.Id == id)
            .Select(item => new { item.CreatedAt, item.UpdatedAt })
            .SingleAsync());

        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal("Regression University", body.GetProperty("institution").GetString());
        Assert.Equal("Bachelor of Science", body.GetProperty("degree").GetString());
        Assert.Equal("Computer Science", body.GetProperty("fieldOfStudy").GetString());
        Assert.Equal("2020-09-01", body.GetProperty("startDate").GetString());
        Assert.Equal("2024-06-15", body.GetProperty("graduationDate").GetString());
        Assert.True(body.GetProperty("createdAt").GetDateTime() > DateTime.UnixEpoch);
        Assert.True(body.GetProperty("updatedAt").GetDateTime() > DateTime.UnixEpoch);
        Assert.True(timestamps.CreatedAt > DateTime.UnixEpoch);
        Assert.True(timestamps.UpdatedAt > DateTime.UnixEpoch);
    }

    [Fact]
    public async Task Education_UpdatePersistsAllSpecFields()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var id = await CreateAsync(alice.Id, "Original University");

        var response = await client.PutAsJsonAsync($"{Url}/{id}", Request(
            ("institution", "Updated University"),
            ("degree", "Master of Science"),
            ("fieldOfStudy", "Data Science"),
            ("startDate", "2021-09-01"),
            ("graduationDate", "2025-06-15")));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal(id, body.GetProperty("id").GetInt32());
        Assert.Equal("Updated University", body.GetProperty("institution").GetString());
        Assert.Equal("Master of Science", body.GetProperty("degree").GetString());
        Assert.Equal("Data Science", body.GetProperty("fieldOfStudy").GetString());
        Assert.Equal("2021-09-01", body.GetProperty("startDate").GetString());
        Assert.Equal("2025-06-15", body.GetProperty("graduationDate").GetString());
    }

    [Fact]
    public async Task Education_InvalidDateRangeReturnsFieldErrorWithoutMutation()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var id = await CreateAsync(alice.Id, "Original University");

        var response = await client.PutAsJsonAsync($"{Url}/{id}", Request(
            ("institution", "Changed University"),
            ("startDate", "2024-06-15"),
            ("graduationDate", "2020-09-01")));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var listResponse = await client.GetAsync($"{Url}?page=1&pageSize=10");
        var list = await listResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty("graduationDate", out _));
        Assert.True(listResponse.IsSuccessStatusCode);
        Assert.Equal("Original University", list.GetProperty("items")[0].GetProperty("institution").GetString());
    }

    [Fact]
    public async Task Education_OtherUsersIdCannotBeUpdatedOrDeleted()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);
        var id = await CreateAsync(alice.Id, "Alice University");

        var update = await bobClient.PutAsJsonAsync($"{Url}/{id}", Request(("institution", "Bob University")));
        var delete = await bobClient.DeleteAsync($"{Url}/{id}");
        var aliceListResponse = await aliceClient.GetAsync($"{Url}?page=1&pageSize=10");
        var aliceList = await aliceListResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal(1, aliceList.GetProperty("items").GetArrayLength());
        Assert.Equal("Alice University", aliceList.GetProperty("items")[0].GetProperty("institution").GetString());
    }

    [Fact]
    public async Task Education_UnknownIdsReturnNotFoundAndOwnedDeleteRemovesRecord()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var unknownUpdate = await client.PutAsJsonAsync($"{Url}/999999", Request());
        var unknownDelete = await client.DeleteAsync($"{Url}/999999");
        var id = await CreateAsync(alice.Id, "Delete University");
        var delete = await client.DeleteAsync($"{Url}/{id}");
        var deleteAgain = await client.DeleteAsync($"{Url}/{id}");

        Assert.Equal(HttpStatusCode.NotFound, unknownUpdate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownDelete.StatusCode);
        Assert.True(delete.IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteAgain.StatusCode);
    }

    private Task<int> CreateAsync(Guid userId, string institution) =>
        factory.WithDbAsync(async db =>
        {
            var education = new Education
            {
                UserId = userId,
                Institution = institution,
                Degree = "Bachelor of Science"
            };
            db.Educations.Add(education);
            await db.SaveChangesAsync();
            return education.Id;
        });

    private static Dictionary<string, object?> Request(params (string Key, object? Value)[] overrides)
    {
        var request = new Dictionary<string, object?>
        {
            ["institution"] = "Regression University",
            ["degree"] = "Bachelor of Science",
            ["fieldOfStudy"] = "Computer Science",
            ["startDate"] = "2020-09-01",
            ["graduationDate"] = "2024-06-15"
        };
        foreach (var (key, value) in overrides)
            request[key] = value;
        return request;
    }
}
