using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace FreelanceRadar.Tests;

public sealed class UserPreferenceRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string Url = "/api/preferences";

    [Fact]
    public async Task UserPreferences_EndpointsRequireAuthentication()
    {
        using var client = factory.CreateClient();
        var get = await client.GetAsync(Url);
        var update = await client.PutAsJsonAsync(Url, PreferenceRequest());

        Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, update.StatusCode);
    }

    [Fact]
    public async Task UserPreferences_GetReturnsSupportedDefaultsAndFullResponseShape()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync(Url);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            [
                "applicationStatusUpdates", "importantPlatformUpdates", "language", "newInvitations",
                "newMatchingOpportunities", "preferredBudgetType", "reminders", "strongMatches", "theme", "updatedAt"
            ],
            body.EnumerateObject().Select(property => property.Name).OrderBy(name => name).ToArray());
        Assert.Contains(body.GetProperty("language").GetString(), new[] { "English", "Arabic" });
        Assert.Contains(body.GetProperty("theme").GetString(), new[] { "Light", "Dark", "System" });
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("preferredBudgetType").GetString()));
        Assert.Contains(body.GetProperty("newMatchingOpportunities").ValueKind, new[] { JsonValueKind.True, JsonValueKind.False });
        Assert.Contains(body.GetProperty("strongMatches").ValueKind, new[] { JsonValueKind.True, JsonValueKind.False });
        Assert.Contains(body.GetProperty("applicationStatusUpdates").ValueKind, new[] { JsonValueKind.True, JsonValueKind.False });
        Assert.Contains(body.GetProperty("newInvitations").ValueKind, new[] { JsonValueKind.True, JsonValueKind.False });
        Assert.Contains(body.GetProperty("importantPlatformUpdates").ValueKind, new[] { JsonValueKind.True, JsonValueKind.False });
        Assert.Contains(body.GetProperty("reminders").ValueKind, new[] { JsonValueKind.True, JsonValueKind.False });
    }

    [Fact]
    public async Task UserPreferences_UpdatePersistsEveryPreferenceAndReturnsFullShape()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PutAsJsonAsync(Url, PreferenceRequest(
            language: "Arabic",
            theme: "Dark",
            preferredBudgetType: "Hourly",
            newMatchingOpportunities: false,
            strongMatches: true,
            applicationStatusUpdates: false,
            newInvitations: true,
            importantPlatformUpdates: false,
            reminders: true));
        var updated = await response.Content.ReadFromJsonAsync<JsonElement>();
        var get = await client.GetFromJsonAsync<JsonElement>(Url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Arabic", updated.GetProperty("language").GetString());
        Assert.Equal("Dark", updated.GetProperty("theme").GetString());
        Assert.Equal("Hourly", updated.GetProperty("preferredBudgetType").GetString());
        Assert.False(updated.GetProperty("newMatchingOpportunities").GetBoolean());
        Assert.True(updated.GetProperty("strongMatches").GetBoolean());
        Assert.False(updated.GetProperty("applicationStatusUpdates").GetBoolean());
        Assert.True(updated.GetProperty("newInvitations").GetBoolean());
        Assert.False(updated.GetProperty("importantPlatformUpdates").GetBoolean());
        Assert.True(updated.GetProperty("reminders").GetBoolean());
        Assert.Equal("Arabic", get.GetProperty("language").GetString());
        Assert.Equal("Dark", get.GetProperty("theme").GetString());
        Assert.Equal("Hourly", get.GetProperty("preferredBudgetType").GetString());
    }

    [Theory]
    [InlineData("language", "Klingon")]
    [InlineData("theme", "Blue")]
    [InlineData("preferredBudgetType", "Daily")]
    public async Task UserPreferences_UnknownEnumsReturnFieldValidationErrors(string field, string value)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var request = new Dictionary<string, object?>
        {
            ["language"] = "English",
            ["theme"] = "System",
            ["preferredBudgetType"] = "Any",
            ["newMatchingOpportunities"] = true,
            ["strongMatches"] = true,
            ["applicationStatusUpdates"] = true,
            ["newInvitations"] = true,
            ["importantPlatformUpdates"] = true,
            ["reminders"] = true
        };
        request[field] = value;

        var response = await client.PutAsJsonAsync(Url, request);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task UserPreferences_MissingEnumsAndNotificationFlagsReturnFieldErrors()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var response = await client.PutAsJsonAsync(Url, new { });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = body.GetProperty("errors");
        Assert.True(errors.TryGetProperty("language", out _));
        Assert.True(errors.TryGetProperty("theme", out _));
        Assert.True(errors.TryGetProperty("preferredBudgetType", out _));
        Assert.True(errors.TryGetProperty("newMatchingOpportunities", out _));
        Assert.True(errors.TryGetProperty("strongMatches", out _));
        Assert.True(errors.TryGetProperty("applicationStatusUpdates", out _));
        Assert.True(errors.TryGetProperty("newInvitations", out _));
        Assert.True(errors.TryGetProperty("importantPlatformUpdates", out _));
        Assert.True(errors.TryGetProperty("reminders", out _));
    }

    [Fact]
    public async Task UserPreferences_AliceAndBobReadAndChangeOnlyTheirOwnSettings()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);

        var aliceUpdate = await aliceClient.PutAsJsonAsync(Url, PreferenceRequest(language: "Arabic", theme: "Dark"));
        var bobBefore = await bobClient.GetFromJsonAsync<JsonElement>(Url);
        var bobUpdate = await bobClient.PutAsJsonAsync(Url, PreferenceRequest(language: "English", theme: "Light"));
        var aliceAfter = await aliceClient.GetFromJsonAsync<JsonElement>(Url);
        var bobAfter = await bobClient.GetFromJsonAsync<JsonElement>(Url);

        Assert.Equal(HttpStatusCode.OK, aliceUpdate.StatusCode);
        Assert.Equal("English", bobBefore.GetProperty("language").GetString());
        Assert.Equal("Arabic", aliceAfter.GetProperty("language").GetString());
        Assert.Equal("Dark", aliceAfter.GetProperty("theme").GetString());
        Assert.Equal("English", bobAfter.GetProperty("language").GetString());
        Assert.Equal("Light", bobAfter.GetProperty("theme").GetString());
    }

    private static object PreferenceRequest(
        string language = "English",
        string theme = "System",
        string preferredBudgetType = "Any",
        bool newMatchingOpportunities = true,
        bool strongMatches = true,
        bool applicationStatusUpdates = true,
        bool newInvitations = true,
        bool importantPlatformUpdates = true,
        bool reminders = true) => new
    {
        language,
        theme,
        preferredBudgetType,
        newMatchingOpportunities,
        strongMatches,
        applicationStatusUpdates,
        newInvitations,
        importantPlatformUpdates,
        reminders
    };
}
