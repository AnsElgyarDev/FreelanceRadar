using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FreelanceRadar.Models;
using Microsoft.EntityFrameworkCore;

namespace FreelanceRadar.Tests;

public sealed class CertificationRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string Url = "/profile/me/certifications";

    [Fact]
    public async Task Certification_EndpointsRequireAuthentication()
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
    public async Task Certification_EmptyListReturnsPaginatedResponse()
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
    public async Task Certification_CreatePersistsSpecFieldsAndCreationTimestamp()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PostAsJsonAsync(Url, Request());
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetInt32();
        var createdAt = await factory.WithDbAsync(db => db.Certifications
            .Where(item => item.Id == id)
            .Select(item => item.CreatedAt)
            .SingleAsync());

        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal("Cloud Practitioner", body.GetProperty("certificateName").GetString());
        Assert.Equal("Regression Certification Board", body.GetProperty("issuingOrganization").GetString());
        Assert.Equal("2023-02-01", body.GetProperty("issueDate").GetString());
        Assert.Equal("https://example.test/credential/123", body.GetProperty("credentialUrl").GetString());
        Assert.True(body.GetProperty("createdAt").GetDateTime() > DateTime.UnixEpoch);
        Assert.True(body.GetProperty("updatedAt").GetDateTime() > DateTime.UnixEpoch);
        Assert.True(createdAt > DateTime.UnixEpoch);
    }

    [Fact]
    public async Task Certification_UpdatePersistsSpecFields()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var id = await CreateAsync(alice.Id, "Original Certification");

        var response = await client.PutAsJsonAsync($"{Url}/{id}", Request(
            ("certificateName", "Updated Certification"),
            ("issuingOrganization", "Updated Board"),
            ("issueDate", "2024-01-01"),
            ("credentialUrl", "https://example.test/credential/456")));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal(id, body.GetProperty("id").GetInt32());
        Assert.Equal("Updated Certification", body.GetProperty("certificateName").GetString());
        Assert.Equal("Updated Board", body.GetProperty("issuingOrganization").GetString());
        Assert.Equal("2024-01-01", body.GetProperty("issueDate").GetString());
        Assert.Equal("https://example.test/credential/456", body.GetProperty("credentialUrl").GetString());
    }

    [Fact]
    public async Task Certification_InvalidCredentialUrlReturnsFieldError()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PostAsJsonAsync(Url, Request(("credentialUrl", "not a URL")));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty("credentialUrl", out _));
    }

    [Fact]
    public async Task Certification_OtherUsersIdCannotBeUpdatedOrDeleted()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);
        var id = await CreateAsync(alice.Id, "Alice Certification");

        var update = await bobClient.PutAsJsonAsync($"{Url}/{id}", Request(("certificateName", "Bob Certification")));
        var delete = await bobClient.DeleteAsync($"{Url}/{id}");
        var aliceListResponse = await aliceClient.GetAsync($"{Url}?page=1&pageSize=10");
        var aliceList = await aliceListResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal(1, aliceList.GetProperty("items").GetArrayLength());
        Assert.Equal("Alice Certification", aliceList.GetProperty("items")[0]
            .GetProperty("certificateName").GetString());
    }

    [Fact]
    public async Task Certification_UnknownIdsReturnNotFoundAndOwnedDeleteRemovesRecord()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var unknownUpdate = await client.PutAsJsonAsync($"{Url}/999999", Request());
        var unknownDelete = await client.DeleteAsync($"{Url}/999999");
        var id = await CreateAsync(alice.Id, "Delete Certification");
        var delete = await client.DeleteAsync($"{Url}/{id}");
        var deleteAgain = await client.DeleteAsync($"{Url}/{id}");

        Assert.Equal(HttpStatusCode.NotFound, unknownUpdate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownDelete.StatusCode);
        Assert.True(delete.IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteAgain.StatusCode);
    }

    private Task<int> CreateAsync(Guid userId, string certificateName) =>
        factory.WithDbAsync(async db =>
        {
            var certification = new Certification
            {
                UserId = userId,
                CertificateName = certificateName
            };
            db.Certifications.Add(certification);
            await db.SaveChangesAsync();
            return certification.Id;
        });

    private static Dictionary<string, object?> Request(params (string Key, object? Value)[] overrides)
    {
        var request = new Dictionary<string, object?>
        {
            ["certificateName"] = "Cloud Practitioner",
            ["issuingOrganization"] = "Regression Certification Board",
            ["issueDate"] = "2023-02-01",
            ["credentialUrl"] = "https://example.test/credential/123"
        };
        foreach (var (key, value) in overrides)
            request[key] = value;
        return request;
    }
}
