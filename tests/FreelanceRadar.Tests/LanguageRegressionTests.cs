using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FreelanceRadar.Models;
using Microsoft.EntityFrameworkCore;

namespace FreelanceRadar.Tests;

public sealed class LanguageRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string Url = "/profile/me/languages";

    [Fact]
    public async Task Language_EndpointsRequireAuthentication()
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
    public async Task Language_EmptyListReturnsPaginatedResponse()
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
    public async Task Language_CreateUsesLanguageAndProficiencyLevelFields()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PostAsJsonAsync(Url, Request());
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(response.IsSuccessStatusCode);
        Assert.True(body.GetProperty("id").GetInt32() > 0);
        Assert.Equal("French", body.GetProperty("language").GetString());
        Assert.Equal("Fluent", body.GetProperty("proficiencyLevel").GetString());
    }

    [Fact]
    public async Task Language_UpdateChangesOwnedLanguageAndProficiency()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var id = await CreateAsync(alice.Id, "French", LanguageProficiency.Fluent);

        var response = await client.PutAsJsonAsync($"{Url}/{id}", Request(
            ("language", "German"),
            ("proficiencyLevel", "Conversational")));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal(id, body.GetProperty("id").GetInt32());
        Assert.Equal("German", body.GetProperty("language").GetString());
        Assert.Equal("Conversational", body.GetProperty("proficiencyLevel").GetString());
    }

    [Theory]
    [InlineData(null, "Fluent", "language")]
    [InlineData("French", null, "proficiencyLevel")]
    public async Task Language_InvalidFieldsReturnFieldErrors(
        string? language,
        string? proficiencyLevel,
        string expectedField)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PostAsJsonAsync(Url, Request(
            ("language", language),
            ("proficiencyLevel", proficiencyLevel)));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty(expectedField, out _));
    }

    [Fact]
    public async Task Language_OtherUsersIdCannotBeUpdatedOrDeleted()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);
        var id = await CreateAsync(alice.Id, "French", LanguageProficiency.Fluent);

        var update = await bobClient.PutAsJsonAsync($"{Url}/{id}", Request(("language", "German")));
        var delete = await bobClient.DeleteAsync($"{Url}/{id}");
        var aliceListResponse = await aliceClient.GetAsync($"{Url}?page=1&pageSize=10");
        var aliceList = await aliceListResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal(1, aliceList.GetProperty("items").GetArrayLength());
        Assert.Equal("French", aliceList.GetProperty("items")[0].GetProperty("language").GetString());
    }

    [Fact]
    public async Task Language_UnknownIdsReturnNotFoundAndOwnedDeleteRemovesRecord()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var unknownUpdate = await client.PutAsJsonAsync($"{Url}/999999", Request());
        var unknownDelete = await client.DeleteAsync($"{Url}/999999");
        var id = await CreateAsync(alice.Id, "French", LanguageProficiency.Fluent);
        var delete = await client.DeleteAsync($"{Url}/{id}");
        var deleteAgain = await client.DeleteAsync($"{Url}/{id}");

        Assert.Equal(HttpStatusCode.NotFound, unknownUpdate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownDelete.StatusCode);
        Assert.True(delete.IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteAgain.StatusCode);
    }

    private Task<int> CreateAsync(Guid userId, string language, LanguageProficiency level) =>
        factory.WithDbAsync(async db =>
        {
            var item = new UserLanguage
            {
                UserId = userId,
                Language = language,
                ProficiencyLevel = level
            };
            db.UserLanguages.Add(item);
            await db.SaveChangesAsync();
            return item.Id;
        });

    private static Dictionary<string, object?> Request(params (string Key, object? Value)[] overrides)
    {
        var request = new Dictionary<string, object?>
        {
            ["language"] = "French",
            ["proficiencyLevel"] = "Fluent"
        };
        foreach (var (key, value) in overrides)
            request[key] = value;
        return request;
    }
}
