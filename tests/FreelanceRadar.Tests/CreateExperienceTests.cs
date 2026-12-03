using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;
using static FreelanceRadar.Tests.ExperienceTestData;

namespace FreelanceRadar.Tests;

public class CreateExperienceTests(ApiFactory f) : IClassFixture<ApiFactory>
{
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
        res.Headers.Location!.ToString().Should().EndWith($"/api/profile/me/experiences/{id}");
        body.GetProperty("jobTitle").GetString().Should().Be("Backend Developer");
        body.GetProperty("companyOrClient").GetString().Should().Be("Tech Solutions");
        body.GetProperty("startDate").GetString().Should().Be("2022-01-01");
        body.GetProperty("endDate").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task OnlyRequiredFields_OptionalsAreNull()
    {
        var c = await f.NewUserClientAsync();

        var res = await c.PostAsJsonAsync(Url, new { jobTitle = "Dev", startDate = "2022-01-01" });

        res.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await res.Json();
        body.GetProperty("companyOrClient").ValueKind.Should().Be(JsonValueKind.Null);
        body.GetProperty("description").ValueKind.Should().Be(JsonValueKind.Null);
        body.GetProperty("endDate").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Title_Required(string? title)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PostAsJsonAsync(Url, Body(("jobTitle", title)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("jobTitle").Should().BeTrue();
    }

    [Theory]
    [InlineData("jobTitle", 151)]
    [InlineData("companyOrClient", 151)]
    [InlineData("description", 2001)]
    public async Task TextTooLong_Returns400(string field, int length)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PostAsJsonAsync(Url, Body((field, new string('a', length))));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn(field).Should().BeTrue();
    }

    [Theory]
    [InlineData("jobTitle", 150)]
    [InlineData("companyOrClient", 150)]
    [InlineData("description", 2000)]
    public async Task TextAtMax_Accepted(string field, int length)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PostAsJsonAsync(Url, Body((field, new string('a', length))));
        res.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task MissingStartDate_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PostAsJsonAsync(Url, Body(("startDate", null)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("startDate").Should().BeTrue();
    }

    [Fact]
    public async Task EndBeforeStart_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PostAsJsonAsync(Url, Body(("startDate", "2022-06-01"), ("endDate", "2022-05-31")));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("endDate").Should().BeTrue();
    }

    [Fact]
    public async Task EndEqualsStart_Accepted()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PostAsJsonAsync(Url, Body(("startDate", "2022-06-01"), ("endDate", "2022-06-01")));
        res.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task BadDateFormat_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PostAsJsonAsync(Url, Body(("startDate", "not-a-date")));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task MoreThan50_Returns400()
    {
        var c = await f.NewUserClientAsync();
        for (var i = 0; i < 50; i++) await CreateAsync(c, ("jobTitle", $"Job {i}"));

        var res = await c.PostAsJsonAsync(Url, Body());

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("experiences").Should().BeTrue();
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
