using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FreelanceRadar.Models;
using Microsoft.EntityFrameworkCore;

namespace FreelanceRadar.Tests;

public sealed class PlatformRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string PlatformsUrl = "/api/platforms";
    private const string ConnectionsUrl = "/api/profile/me/platform-connections";

    [Fact]
    public async Task Platform_ListEndpointsRequireAuthentication()
    {
        using var client = factory.CreateClient();

        var platforms = await client.GetAsync(PlatformsUrl);
        var connections = await client.GetAsync(ConnectionsUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, platforms.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, connections.StatusCode);
    }

    [Fact]
    public async Task Platform_ListReturnsSupportedMetadataAndPagination()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{PlatformsUrl}?page=1&pageSize=10");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var items = body.GetProperty("items").EnumerateArray().ToArray();
        var names = items.Select(item => item.GetProperty("displayName").GetString()).ToArray();

        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal(1, body.GetProperty("page").GetInt32());
        Assert.Equal(10, body.GetProperty("pageSize").GetInt32());
        Assert.Equal(items.Length, body.GetProperty("totalCount").GetInt32());
        Assert.True(body.GetProperty("totalPages").GetInt32() > 0);
        Assert.False(body.GetProperty("hasPreviousPage").GetBoolean());
        Assert.Equal(
            new[] { "Freelancer.com", "Khamsat", "Mostaql", "Nafezly", "Upwork" },
            names.OrderBy(name => name, StringComparer.Ordinal).ToArray());

        var platform = items[0];
        Assert.True(platform.GetProperty("id").GetInt32() > 0);
        Assert.False(string.IsNullOrWhiteSpace(platform.GetProperty("displayName").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(platform.GetProperty("slug").GetString()));
        Assert.True(platform.TryGetProperty("integrationStatus", out _));
        Assert.True(platform.TryGetProperty("isEnabled", out _));
        Assert.True(platform.TryGetProperty("isOfficialIntegrationAvailable", out _));
    }

    [Fact]
    public async Task Platform_ConnectionsListReturnsEmptyPageForNewUser()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{ConnectionsUrl}?page=1&pageSize=10");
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
    public async Task Platform_ConnectionListReturnsPerUserStatusAndAuditMetadata()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var platformId = await GetPlatformIdAsync();
        await AddConnectionAsync(alice.Id, platformId);

        var response = await client.GetAsync($"{ConnectionsUrl}?page=1&pageSize=10");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var connection = body.GetProperty("items")[0];

        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal(1, body.GetProperty("items").GetArrayLength());
        Assert.Equal(1, body.GetProperty("totalCount").GetInt32());
        Assert.Equal(platformId, connection.GetProperty("platformId").GetInt32());
        Assert.Equal("Freelancer.com", connection.GetProperty("platformDisplayName").GetString());
        Assert.Equal("freelancer", connection.GetProperty("platformSlug").GetString());
        Assert.Equal("ManualPlatformLink", connection.GetProperty("connectionMethod").GetString());
        Assert.Equal("Connected", connection.GetProperty("connectionStatus").GetString());
        Assert.Equal("regression-account-ref", connection.GetProperty("externalAccountReference").GetString());
        Assert.Equal(JsonValueKind.Null, connection.GetProperty("lastSyncAt").ValueKind);
        Assert.Equal(JsonValueKind.Null, connection.GetProperty("lastError").ValueKind);
        Assert.True(connection.GetProperty("createdAt").GetDateTime() > DateTime.UnixEpoch);
        Assert.True(connection.GetProperty("updatedAt").GetDateTime() > DateTime.UnixEpoch);
        Assert.False(connection.TryGetProperty("password", out _));
    }

    [Fact]
    public async Task Platform_ConnectionListIsIsolatedBetweenUsers()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);
        var platformId = await GetPlatformIdAsync();
        await AddConnectionAsync(alice.Id, platformId);

        var aliceResponse = await aliceClient.GetAsync($"{ConnectionsUrl}?page=1&pageSize=10");
        var aliceBody = await aliceResponse.Content.ReadFromJsonAsync<JsonElement>();
        var bobResponse = await bobClient.GetAsync($"{ConnectionsUrl}?page=1&pageSize=10");
        var bobBody = await bobResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(aliceResponse.IsSuccessStatusCode);
        Assert.Equal(1, aliceBody.GetProperty("items").GetArrayLength());
        Assert.True(bobResponse.IsSuccessStatusCode);
        Assert.Empty(bobBody.GetProperty("items").EnumerateArray());
        Assert.Equal(0, bobBody.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData("page", 0)]
    [InlineData("pageSize", 0)]
    public async Task Platform_InvalidPaginationValueReturnsValidationError(string parameter, int value)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{ConnectionsUrl}?{parameter}={value}");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty(parameter, out _));
    }

    private Task<int> GetPlatformIdAsync() =>
        factory.WithDbAsync(db => db.Platforms
            .Where(platform => platform.DisplayName == "Freelancer.com")
            .Select(platform => platform.Id)
            .SingleAsync());

    private Task AddConnectionAsync(Guid userId, int platformId) =>
        factory.WithDbAsync(async db =>
        {
            db.UserPlatformConnections.Add(new UserPlatformConnection
            {
                UserId = userId,
                PlatformId = platformId,
                ConnectionMethod = PlatformConnectionMethod.ManualPlatformLink,
                ConnectionStatus = PlatformConnectionStatus.Connected,
                ExternalAccountReference = "regression-account-ref"
            });
            await db.SaveChangesAsync();
        });
}
