using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace FreelanceRadar.Tests;

public sealed class EndpointLocationRegressionTests(RegressionApiFactory factory)
    : IClassFixture<RegressionApiFactory>
{
    [Fact]
    public async Task CreateLocationsMatchTheActualMappedRoutes()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var trackId = await factory.WithDbAsync(db => db.ProfessionalTracks
            .OrderBy(track => track.Id)
            .Select(track => track.Id)
            .FirstAsync());

        var experience = await client.PostAsJsonAsync(
            "/api/profile/me/experiences",
            new { jobTitle = "Developer", startDate = "2024-01-01" });
        var education = await client.PostAsJsonAsync(
            "/profile/me/educations",
            new { institution = "Example University", degree = "BSc" });
        var certification = await client.PostAsJsonAsync(
            "/profile/me/certifications",
            new { certificateName = "Cloud Associate" });
        var language = await client.PostAsJsonAsync(
            "/profile/me/languages",
            new { language = "French", proficiencyLevel = "Fluent" });
        var track = await client.PostAsJsonAsync(
            "/profile/me/tracks",
            new { trackId, experienceLevel = "Senior" });

        Assert.Equal(HttpStatusCode.Created, experience.StatusCode);
        Assert.Equal(HttpStatusCode.Created, education.StatusCode);
        Assert.Equal(HttpStatusCode.Created, certification.StatusCode);
        Assert.Equal(HttpStatusCode.Created, language.StatusCode);
        Assert.Equal(HttpStatusCode.Created, track.StatusCode);
        await AssertLocationMatchesIdAsync("/api/profile/me/experiences", experience);
        await AssertLocationMatchesIdAsync("/profile/me/educations", education);
        await AssertLocationMatchesIdAsync("/profile/me/certifications", certification);
        await AssertLocationMatchesIdAsync("/profile/me/languages", language);
        Assert.Equal($"/profile/me/tracks/{trackId}", track.Headers.Location?.OriginalString);
    }

    private static async Task AssertLocationMatchesIdAsync(string route, HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"{route}/{body.GetProperty("id").GetInt32()}", response.Headers.Location?.OriginalString);
    }
}
