using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace FreelanceRadar.Tests;

public sealed class CvRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string Url = "/api/cv";

    [Fact]
    public async Task Cv_EndpointsRequireAuthentication()
    {
        using var client = factory.CreateClient();

        var upload = await UploadAsync(client);
        var get = await client.GetAsync(Url);
        var download = await client.GetAsync($"{Url}/file");
        var delete = await client.DeleteAsync(Url);
        var startAnalysis = await client.PostAsync($"{Url}/analysis", null);
        var getAnalysis = await client.GetAsync($"{Url}/analysis");
        var updateAnalysis = await client.PutAsJsonAsync($"{Url}/analysis", ValidDraft());
        var confirmAnalysis = await client.PostAsync($"{Url}/analysis/confirm", null);
        var discardAnalysis = await client.PostAsync($"{Url}/analysis/discard", null);

        Assert.Equal(HttpStatusCode.Unauthorized, upload.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, download.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, delete.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, startAnalysis.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, getAnalysis.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, updateAnalysis.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, confirmAnalysis.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, discardAnalysis.StatusCode);
    }

    [Fact]
    public async Task Cv_MissingFileReturnsNotFoundForReadDownloadDeleteAndAnalysis()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var get = await client.GetAsync(Url);
        var download = await client.GetAsync($"{Url}/file");
        var delete = await client.DeleteAsync(Url);
        var startAnalysis = await client.PostAsync($"{Url}/analysis", null);
        var getAnalysis = await client.GetAsync($"{Url}/analysis");

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, download.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, startAnalysis.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, getAnalysis.StatusCode);
    }

    [Fact]
    public async Task Cv_UploadStoresPrivateFileAndReturnsMetadataWithoutInternalPath()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var bytes = PdfBytes("%PDF-1.7\nsynthetic resume");

        var upload = await UploadAsync(client, "alice-resume.pdf", bytes);
        var body = await upload.Content.ReadFromJsonAsync<JsonElement>();
        var getResponse = await client.GetAsync(Url);
        var getBody = await getResponse.Content.ReadFromJsonAsync<JsonElement>();
        var download = await client.GetAsync($"{Url}/file");
        var downloadedBytes = await download.Content.ReadAsByteArrayAsync();
        var exposed = body.GetRawText();

        Assert.True(upload.IsSuccessStatusCode);
        Assert.Equal("alice-resume.pdf", body.GetProperty("fileName").GetString());
        Assert.Equal("application/pdf", body.GetProperty("contentType").GetString());
        Assert.Equal(bytes.Length, body.GetProperty("sizeBytes").GetInt64());
        Assert.True(body.GetProperty("uploadedAt").GetDateTime() > DateTime.UnixEpoch);
        Assert.False(exposed.Contains("StoragePath", StringComparison.OrdinalIgnoreCase));
        Assert.False(exposed.Contains("uploads", StringComparison.OrdinalIgnoreCase));
        Assert.True(getResponse.IsSuccessStatusCode);
        Assert.Equal(body.GetProperty("id").GetInt32(), getBody.GetProperty("id").GetInt32());
        Assert.True(download.IsSuccessStatusCode);
        Assert.Equal(bytes, downloadedBytes);
    }

    [Theory]
    [InlineData("resume.exe", "application/octet-stream", "not a pdf")]
    [InlineData("resume.pdf", "application/pdf", "not a pdf")]
    [InlineData("resume.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document", "not a zip file")]
    [InlineData("resume.pdf", "application/pdf", "")]
    public async Task Cv_InvalidFileTypeOrContentIsRejected(string fileName, string contentType, string content)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await UploadAsync(client, fileName, Encoding.UTF8.GetBytes(content), contentType);

        Assert.False(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Cv_ReplacementReturnsLatestFileAndDeleteRemovesIt()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var firstBytes = PdfBytes("%PDF-1.4\nfirst synthetic resume");
        var secondBytes = PdfBytes("%PDF-1.7\nsecond synthetic resume");
        var firstUpload = await UploadAsync(client, "first-resume.pdf", firstBytes);
        var firstBody = await firstUpload.Content.ReadFromJsonAsync<JsonElement>();
        var secondUpload = await UploadAsync(client, "second-resume.pdf", secondBytes);
        var secondBody = await secondUpload.Content.ReadFromJsonAsync<JsonElement>();
        var current = await client.GetAsync(Url);
        var currentBody = await current.Content.ReadFromJsonAsync<JsonElement>();
        var currentFile = await client.GetAsync($"{Url}/file");
        var delete = await client.DeleteAsync(Url);
        var getAfterDelete = await client.GetAsync(Url);
        var downloadAfterDelete = await client.GetAsync($"{Url}/file");

        Assert.True(firstUpload.IsSuccessStatusCode);
        Assert.True(secondUpload.IsSuccessStatusCode);
        Assert.NotEqual(firstBody.GetProperty("id").GetInt32(), secondBody.GetProperty("id").GetInt32());
        Assert.True(current.IsSuccessStatusCode);
        Assert.Equal(secondBody.GetProperty("id").GetInt32(), currentBody.GetProperty("id").GetInt32());
        Assert.True(currentFile.IsSuccessStatusCode);
        Assert.Equal(secondBytes, await currentFile.Content.ReadAsByteArrayAsync());
        Assert.True(delete.IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NotFound, getAfterDelete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, downloadAfterDelete.StatusCode);
    }

    [Fact]
    public async Task Cv_AnalysisCanBeReviewedUpdatedAndConfirmed()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        await UploadAsync(client);

        var start = await client.PostAsync($"{Url}/analysis", null);
        var started = await start.Content.ReadFromJsonAsync<JsonElement>();
        var get = await client.GetAsync($"{Url}/analysis");
        var beforeReview = await get.Content.ReadFromJsonAsync<JsonElement>();
        var update = await client.PutAsJsonAsync($"{Url}/analysis", ValidDraft());
        var reviewed = await update.Content.ReadFromJsonAsync<JsonElement>();
        var confirm = await client.PostAsync($"{Url}/analysis/confirm", null);
        var confirmed = await confirm.Content.ReadFromJsonAsync<JsonElement>();
        var afterConfirmResponse = await client.GetAsync($"{Url}/analysis");
        var afterConfirm = await afterConfirmResponse.Content.ReadFromJsonAsync<JsonElement>();
        var savedSummary = await factory.WithDbAsync(db => db.FreelancerProfiles
            .Where(profile => profile.UserId == alice.Id)
            .Select(profile => profile.Bio)
            .SingleOrDefaultAsync());

        Assert.True(start.IsSuccessStatusCode);
        Assert.True(get.IsSuccessStatusCode);
        Assert.Equal("Completed", started.GetProperty("status").GetString());
        Assert.True(started.TryGetProperty("extractedData", out var extractedData));
        Assert.False(started.TryGetProperty("data", out _));
        Assert.False(started.TryGetProperty("cvFileId", out _));
        Assert.Equal(
            new[] { "certifications", "education", "experiences", "projects", "skills", "summary", "tracks" },
            extractedData.EnumerateObject().Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal));
        Assert.Equal("Completed", beforeReview.GetProperty("status").GetString());
        Assert.Equal("Regression summary for confirmed review.", reviewed.GetProperty("extractedData")
            .GetProperty("summary").GetString());
        Assert.True(confirm.IsSuccessStatusCode);
        Assert.NotEqual(JsonValueKind.Null, confirmed.GetProperty("confirmedAt").ValueKind);
        Assert.True(afterConfirmResponse.IsSuccessStatusCode);
        Assert.Equal("Regression summary for confirmed review.", afterConfirm.GetProperty("extractedData")
            .GetProperty("summary").GetString());
        Assert.Equal("Regression summary for confirmed review.", savedSummary);
    }

    [Fact]
    public async Task Cv_AnalysisRejectsInvalidReviewData()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        await UploadAsync(client);
        await client.PostAsync($"{Url}/analysis", null);

        var invalid = await client.PutAsJsonAsync($"{Url}/analysis", new { summary = 123 });
        var currentResponse = await client.GetAsync($"{Url}/analysis");
        var current = await currentResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(invalid.IsSuccessStatusCode);
        Assert.True(currentResponse.IsSuccessStatusCode);
        Assert.Equal(JsonValueKind.Array, current.GetProperty("extractedData").GetProperty("tracks").ValueKind);
    }

    [Fact]
    public async Task Cv_AnotherUserCannotReadDownloadDeleteOrChangeAliceAnalysis()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);
        await UploadAsync(aliceClient);
        await aliceClient.PostAsync($"{Url}/analysis", null);

        var bobGet = await bobClient.GetAsync(Url);
        var bobDownload = await bobClient.GetAsync($"{Url}/file");
        var bobDelete = await bobClient.DeleteAsync(Url);
        var bobStart = await bobClient.PostAsync($"{Url}/analysis", null);
        var bobAnalysis = await bobClient.GetAsync($"{Url}/analysis");
        var bobUpdate = await bobClient.PutAsJsonAsync($"{Url}/analysis", ValidDraft());
        var bobConfirm = await bobClient.PostAsync($"{Url}/analysis/confirm", null);
        var aliceGet = await aliceClient.GetAsync(Url);
        var aliceAnalysis = await aliceClient.GetAsync($"{Url}/analysis");

        Assert.Equal(HttpStatusCode.NotFound, bobGet.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, bobDownload.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, bobDelete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, bobStart.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, bobAnalysis.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, bobUpdate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, bobConfirm.StatusCode);
        Assert.True(aliceGet.IsSuccessStatusCode);
        Assert.True(aliceAnalysis.IsSuccessStatusCode);
    }

    private static async Task<HttpResponseMessage> UploadAsync(
        HttpClient client,
        string fileName = "regression-resume.pdf",
        byte[]? bytes = null,
        string contentType = "application/pdf")
    {
        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent(bytes ?? PdfBytes("%PDF-1.7\nsynthetic resume"));
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        return await client.PostAsync(Url, form);
    }

    private static byte[] PdfBytes(string content) => Encoding.UTF8.GetBytes(content);

    private static object ValidDraft() => new
    {
        summary = "Regression summary for confirmed review.",
        tracks = Array.Empty<object>(),
        skills = Array.Empty<object>(),
        experiences = Array.Empty<object>(),
        education = Array.Empty<object>(),
        certifications = Array.Empty<object>(),
        projects = Array.Empty<object>()
    };
}
