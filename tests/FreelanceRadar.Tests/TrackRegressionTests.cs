using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FreelanceRadar.Models;
using Microsoft.EntityFrameworkCore;

namespace FreelanceRadar.Tests;

public sealed class TrackRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string CatalogUrl = "/tracks";
    private const string MineUrl = "/profile/me/tracks";

    [Fact]
    public async Task Track_EndpointsRequireAuthentication()
    {
        using var client = factory.CreateClient();

        var catalog = await client.GetAsync(CatalogUrl);
        var mine = await client.GetAsync(MineUrl);
        var create = await client.PostAsJsonAsync(MineUrl, AddRequest());
        var update = await client.PutAsJsonAsync($"{MineUrl}/1", UpdateRequest());
        var delete = await client.DeleteAsync($"{MineUrl}/1");

        Assert.Equal(HttpStatusCode.Unauthorized, catalog.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, mine.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, create.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, update.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, delete.StatusCode);
    }

    [Fact]
    public async Task Track_CatalogReturnsPaginatedTrackRecords()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{CatalogUrl}?page=1&pageSize=10");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(response.IsSuccessStatusCode);
        Assert.True(body.GetProperty("items").GetArrayLength() > 0);
        Assert.Equal(1, body.GetProperty("page").GetInt32());
        Assert.Equal(10, body.GetProperty("pageSize").GetInt32());
        Assert.True(body.GetProperty("totalCount").GetInt32() > 0);
        Assert.True(body.GetProperty("totalPages").GetInt32() > 0);
        var item = body.GetProperty("items")[0];
        Assert.True(item.GetProperty("id").GetInt32() > 0);
        Assert.False(string.IsNullOrWhiteSpace(item.GetProperty("name").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(item.GetProperty("slug").GetString()));
    }

    [Fact]
    public async Task Track_MyTracksReturnsPaginatedEmptyListForNewUser()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{MineUrl}?page=1&pageSize=10");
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
    public async Task Track_AddAndUpdateKeepDistinctExperienceLevelsPerTrack()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var trackIds = await GetTwoTrackIdsAsync();

        var addFirst = await client.PostAsJsonAsync(MineUrl, AddRequest(trackIds[0], "Junior"));
        var firstBody = await addFirst.Content.ReadFromJsonAsync<JsonElement>();
        var addSecond = await client.PostAsJsonAsync(MineUrl, AddRequest(trackIds[1], "Expert"));
        var secondBody = await addSecond.Content.ReadFromJsonAsync<JsonElement>();
        var update = await client.PutAsJsonAsync($"{MineUrl}/{trackIds[0]}", UpdateRequest("Mid-Level"));
        var updatedBody = await update.Content.ReadFromJsonAsync<JsonElement>();
        var listResponse = await client.GetAsync($"{MineUrl}?page=1&pageSize=10");
        var list = await listResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(addFirst.IsSuccessStatusCode);
        Assert.True(addSecond.IsSuccessStatusCode);
        Assert.Equal(trackIds[0], firstBody.GetProperty("trackId").GetInt32());
        Assert.Equal("Junior", firstBody.GetProperty("experienceLevel").GetString());
        Assert.Equal(trackIds[1], secondBody.GetProperty("trackId").GetInt32());
        Assert.Equal("Expert", secondBody.GetProperty("experienceLevel").GetString());
        Assert.True(update.IsSuccessStatusCode);
        Assert.Equal("Mid-Level", updatedBody.GetProperty("experienceLevel").GetString());
        Assert.True(listResponse.IsSuccessStatusCode);
        Assert.Equal(2, list.GetProperty("items").GetArrayLength());
        Assert.Contains(list.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("experienceLevel").GetString() == "Expert");
        Assert.Contains(list.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("experienceLevel").GetString() == "Mid-Level");
    }

    [Theory]
    [InlineData(0, "Junior", "trackId")]
    [InlineData(1, null, "experienceLevel")]
    [InlineData(1, "Unsupported", "experienceLevel")]
    public async Task Track_InvalidAddInputsReturnFieldErrors(int trackId, string? level, string expectedField)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PostAsJsonAsync(MineUrl, AddRequest(trackId, level));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty(expectedField, out _));
    }

    [Fact]
    public async Task Track_UnknownTrackCannotBeAddedAndUnknownUserTrackCannotBeUpdatedOrRemoved()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var unknownAdd = await client.PostAsJsonAsync(MineUrl, AddRequest(999999, "Senior"));
        var unknownUpdate = await client.PutAsJsonAsync($"{MineUrl}/999999", UpdateRequest("Senior"));
        var unknownRemove = await client.DeleteAsync($"{MineUrl}/999999");
        var addBody = await unknownAdd.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(unknownAdd.IsSuccessStatusCode);
        Assert.True(addBody.GetProperty("errors").TryGetProperty("trackId", out _));
        Assert.Equal(HttpStatusCode.NotFound, unknownUpdate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownRemove.StatusCode);
    }

    [Fact]
    public async Task Track_OtherUsersCannotReadUpdateOrRemoveAliceTracks()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);
        var trackId = (await GetTwoTrackIdsAsync())[0];

        var add = await aliceClient.PostAsJsonAsync(MineUrl, AddRequest(trackId, "Senior"));
        var bobReadResponse = await bobClient.GetAsync($"{MineUrl}?page=1&pageSize=10");
        var bobRead = await bobReadResponse.Content.ReadFromJsonAsync<JsonElement>();
        var bobUpdate = await bobClient.PutAsJsonAsync($"{MineUrl}/{trackId}", UpdateRequest("Expert"));
        var bobRemove = await bobClient.DeleteAsync($"{MineUrl}/{trackId}");
        var aliceReadResponse = await aliceClient.GetAsync($"{MineUrl}?page=1&pageSize=10");
        var aliceRead = await aliceReadResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(add.IsSuccessStatusCode);
        Assert.True(bobReadResponse.IsSuccessStatusCode);
        Assert.Empty(bobRead.GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, bobUpdate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, bobRemove.StatusCode);
        Assert.Equal(1, aliceRead.GetProperty("items").GetArrayLength());
        Assert.Equal("Senior", aliceRead.GetProperty("items")[0].GetProperty("experienceLevel").GetString());
    }

    [Fact]
    public async Task Track_RemoveDeletesOnlySelectedTrack()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var trackIds = await GetTwoTrackIdsAsync();
        await client.PostAsJsonAsync(MineUrl, AddRequest(trackIds[0], "Junior"));
        await client.PostAsJsonAsync(MineUrl, AddRequest(trackIds[1], "Expert"));

        var remove = await client.DeleteAsync($"{MineUrl}/{trackIds[0]}");
        var removeAgain = await client.DeleteAsync($"{MineUrl}/{trackIds[0]}");
        var listResponse = await client.GetAsync($"{MineUrl}?page=1&pageSize=10");
        var list = await listResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(remove.IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NotFound, removeAgain.StatusCode);
        Assert.True(listResponse.IsSuccessStatusCode);
        Assert.Single(list.GetProperty("items").EnumerateArray());
        Assert.Equal(trackIds[1], list.GetProperty("items")[0].GetProperty("trackId").GetInt32());
    }

    private Task<int[]> GetTwoTrackIdsAsync() =>
        factory.WithDbAsync(db => db.ProfessionalTracks
            .OrderBy(track => track.Id)
            .Select(track => track.Id)
            .Take(2)
            .ToArrayAsync());

    private static Dictionary<string, object?> AddRequest(int trackId = 1, string? level = "Mid-Level") =>
        new()
        {
            ["trackId"] = trackId,
            ["experienceLevel"] = level
        };

    private static Dictionary<string, object?> UpdateRequest(string? level = "Senior") =>
        new()
        {
            ["experienceLevel"] = level
        };
}
