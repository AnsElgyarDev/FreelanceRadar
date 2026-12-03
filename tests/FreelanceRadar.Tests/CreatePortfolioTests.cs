using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;
using static FreelanceRadar.Tests.PortfolioTestData;

namespace FreelanceRadar.Tests;

public class CreatePortfolioTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    private static string UrlOfLength(int length) => "https://a.com/" + new string('a', length - "https://a.com/".Length);

    [Fact]
    public async Task WithoutToken_Returns401()
    {
        var res = await f.ClientFor().PostAsJsonAsync(Url, Body());
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task InactiveUser_Returns401()
    {
        var c = f.ClientFor(await f.CreateUserAsync(active: false));
        var res = await c.PostAsJsonAsync(Url, Body());
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Valid_Returns201_WithLocationAndBody()
    {
        var c = await f.NewUserClientAsync();

        var res = await c.PostAsJsonAsync(Url, Body());

        res.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await res.Json();
        var id = body.GetProperty("id").GetInt32();
        res.Headers.Location!.ToString().Should().EndWith($"/api/profile/me/portfolios/{id}");
        body.GetProperty("projectName").GetString().Should().Be("E-Commerce API");
        body.GetProperty("createdAt").GetDateTime().Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        body.GetProperty("updatedAt").GetDateTime().Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        body.GetProperty("projectUrl").GetString().Should().Be("https://example.com/project");
        body.GetProperty("imageUrl").GetString().Should().Be("https://example.com/image.png");
        body.GetProperty("completedAt").GetString().Should().Be("2024-06-15");
    }

    [Fact]
    public async Task OnlyProjectName_OptionalsAreNull()
    {
        var c = await f.NewUserClientAsync();

        var res = await c.PostAsJsonAsync(Url, new { projectName = "Only title" });

        res.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await res.Json();
        foreach (var field in new[] { "description", "projectUrl", "imageUrl", "completedAt" })
            body.GetProperty(field).ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ProjectName_Required(string? projectName)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PostAsJsonAsync(Url, Body(("projectName", projectName)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("projectName").Should().BeTrue();
    }

    [Theory]
    [InlineData("projectName", 151)]
    [InlineData("description", 2001)]
    public async Task TextTooLong_Returns400(string field, int length)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PostAsJsonAsync(Url, Body((field, new string('a', length))));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn(field).Should().BeTrue();
    }

    [Theory]
    [InlineData("projectName", 150)]
    [InlineData("description", 2000)]
    public async Task TextAtMax_Accepted(string field, int length)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PostAsJsonAsync(Url, Body((field, new string('a', length))));
        res.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Theory]
    [InlineData("projectUrl", "ftp://example.com/file")]
    [InlineData("projectUrl", "javascript:alert(1)")]
    [InlineData("projectUrl", "not a url")]
    [InlineData("imageUrl", "ftp://example.com/img.png")]
    [InlineData("imageUrl", "just-text")]
    public async Task InvalidUrl_Returns400(string field, string value)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PostAsJsonAsync(Url, Body((field, value)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn(field).Should().BeTrue();
    }

    [Theory]
    [InlineData("projectUrl", "http://example.com")]
    [InlineData("projectUrl", "https://example.com/a?b=1")]
    [InlineData("imageUrl", "https://cdn.example.com/x.png")]
    public async Task ValidHttpOrHttpsUrl_Accepted(string field, string value)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PostAsJsonAsync(Url, Body((field, value)));
        res.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Theory]
    [InlineData("projectUrl")]
    [InlineData("imageUrl")]
    public async Task UrlTooLong_Returns400(string field)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PostAsJsonAsync(Url, Body((field, UrlOfLength(501))));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn(field).Should().BeTrue();
    }

    [Theory]
    [InlineData("projectUrl")]
    [InlineData("imageUrl")]
    public async Task UrlAtMaxLength_Accepted(string field)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PostAsJsonAsync(Url, Body((field, UrlOfLength(500))));
        res.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task BadDateFormat_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PostAsJsonAsync(Url, Body(("completedAt", "not-a-date")));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task MoreThan50_Returns400()
    {
        var c = await f.NewUserClientAsync();
        for (var i = 0; i < 50; i++) await CreateAsync(c, ("projectName", $"Project {i}"));

        var res = await c.PostAsJsonAsync(Url, Body());

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("portfolios").Should().BeTrue();
    }

    [Fact]
    public async Task Limit50_IsPerUser()
    {
        var a = await f.NewUserClientAsync();
        var b = await f.NewUserClientAsync();
        for (var i = 0; i < 50; i++) await CreateAsync(a);

        var res = await b.PostAsJsonAsync(Url, Body());

        res.StatusCode.Should().Be(HttpStatusCode.Created);
    }
}
