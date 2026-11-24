using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;
using static FreelanceRadar.Tests.PortfolioTestData;

namespace FreelanceRadar.Tests;

public class UpdatePortfolioTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task WithoutToken_Returns401()
    {
        var res = await f.ClientFor().PutAsJsonAsync($"{Url}/1", Body());
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Valid_Returns200_AndUpdatesFields()
    {
        var c = await f.NewUserClientAsync();
        var id = await CreateAsync(c);

        var res = await c.PutAsJsonAsync($"{Url}/{id}", Body(
            ("title", "Updated"), ("description", null), ("projectUrl", "http://new.example.com"),
            ("imageUrl", null), ("completedAt", "2025-01-02")));

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await res.Json();
        body.GetProperty("id").GetInt32().Should().Be(id);
        body.GetProperty("title").GetString().Should().Be("Updated");
        body.GetProperty("description").ValueKind.Should().Be(JsonValueKind.Null);
        body.GetProperty("projectUrl").GetString().Should().Be("http://new.example.com");
        body.GetProperty("imageUrl").ValueKind.Should().Be(JsonValueKind.Null);
        body.GetProperty("completedAt").GetString().Should().Be("2025-01-02");

        var list = await (await c.GetAsync(Url)).Json();
        list.GetArrayLength().Should().Be(1);
        list[0].GetProperty("title").GetString().Should().Be("Updated");
    }

    [Fact]
    public async Task UnknownId_Returns404()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync($"{Url}/999999", Body());
        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task NonNumericId_Returns404()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync($"{Url}/abc", Body());
        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task OtherUsersRecord_Returns404_AndIsNotChanged()
    {
        var owner = await f.NewUserClientAsync();
        var other = await f.NewUserClientAsync();
        var id = await CreateAsync(owner, ("title", "Original"));

        var res = await other.PutAsJsonAsync($"{Url}/{id}", Body(("title", "Hacked")));

        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var list = await (await owner.GetAsync(Url)).Json();
        list[0].GetProperty("title").GetString().Should().Be("Original");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task EmptyTitle_Returns400(string? title)
    {
        var c = await f.NewUserClientAsync();
        var id = await CreateAsync(c);
        var res = await c.PutAsJsonAsync($"{Url}/{id}", Body(("title", title)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("title").Should().BeTrue();
    }

    [Fact]
    public async Task InvalidUrl_Returns400_AndNothingChanges()
    {
        var c = await f.NewUserClientAsync();
        var id = await CreateAsync(c, ("title", "Original"));

        var res = await c.PutAsJsonAsync($"{Url}/{id}", Body(("title", "Changed"), ("projectUrl", "ftp://bad.com")));

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("projectUrl").Should().BeTrue();
        var list = await (await c.GetAsync(Url)).Json();
        list[0].GetProperty("title").GetString().Should().Be("Original");
    }
}
