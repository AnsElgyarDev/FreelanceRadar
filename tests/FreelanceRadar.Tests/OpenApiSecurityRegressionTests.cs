using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;

namespace FreelanceRadar.Tests;

public sealed class OpenApiSecurityRegressionTests(RegressionApiFactory factory)
    : IClassFixture<RegressionApiFactory>
{
    [Fact]
    public async Task OpenApiDocumentsBearerSecurityProtectedRoutesAndCvAnalysisDtos()
    {
        using var openApiFactory = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var client = openApiFactory.CreateClient();
        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        var bearer = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", bearer.GetProperty("type").GetString());
        Assert.Equal("bearer", bearer.GetProperty("scheme").GetString());
        Assert.Equal("JWT", bearer.GetProperty("bearerFormat").GetString());

        var paths = document.GetProperty("paths");
        var protectedOperation = paths.EnumerateObject().First(x => x.Name.TrimEnd((char)47) == "/api/profile/me/experiences").Value.GetProperty("get");
        var publicHealthOperation = paths.GetProperty("/health").GetProperty("get");
        var publicLoginOperation = paths.GetProperty("/api/auth/login").GetProperty("post");
        Assert.Contains(
            protectedOperation.GetProperty("security").EnumerateArray(),
            requirement => requirement.TryGetProperty("Bearer", out _));
        Assert.False(publicHealthOperation.TryGetProperty("security", out _));
        Assert.False(publicLoginOperation.TryGetProperty("security", out _));

        var schemas = document.GetProperty("components").GetProperty("schemas");
        var responseProperties = schemas.GetProperty("CvAnalysisResponse").GetProperty("properties");
        var extractedDataProperties = schemas.GetProperty("ExtractedProfileData").GetProperty("properties");
        Assert.Equal(
            new[] { "completedAt", "confirmedAt", "errorMessage", "extractedData", "status" },
            responseProperties.EnumerateObject().Select(property => property.Name)
                .OrderBy(name => name, StringComparer.Ordinal));
        Assert.Equal(
            new[] { "certifications", "education", "experiences", "projects", "skills", "summary", "tracks" },
            extractedDataProperties.EnumerateObject().Select(property => property.Name)
                .OrderBy(name => name, StringComparer.Ordinal));
    }
}
