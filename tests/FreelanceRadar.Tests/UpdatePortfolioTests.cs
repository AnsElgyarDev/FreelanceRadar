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
        var before = await (await c.GetAsync($"{Url}?page=1&pageSize=10")).Json();
        var originalUpdatedAt = before.GetProperty("items")[0].GetProperty("updatedAt").GetDateTime();
        await Task.Delay(10);

        var res = await c.PutAsJsonAsync($"{Url}/{id}", Body(
            ("projectName", "Updated"), ("description", null), ("projectUrl", "http://new.example.com"),
            ("imageUrl", null), ("completedAt", "2025-01-02")));

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await res.Json();
        body.GetProperty("id").GetInt32().Should().Be(id);
        body.GetProperty("projectName").GetString().Should().Be("Updated");
        body.GetProperty("description").ValueKind.Should().Be(JsonValueKind.Null);
        body.GetProperty("projectUrl").GetString().Should().Be("http://new.example.com");
        body.GetProperty("imageUrl").ValueKind.Should().Be(JsonValueKind.Null);
        body.GetProperty("completedAt").GetString().Should().Be("2025-01-02");
        body.GetProperty("createdAt").GetDateTime().Should().Be(before.GetProperty("items")[0].GetProperty("createdAt").GetDateTime());
        body.GetProperty("updatedAt").GetDateTime().Should().BeAfter(originalUpdatedAt);

        var list = await (await c.GetAsync($"{Url}?page=1&pageSize=10")).Json();
        list.GetProperty("items").GetArrayLength().Should().Be(1);
        list.GetProperty("items")[0].GetProperty("projectName").GetString().Should().Be("Updated");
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
        var id = await CreateAsync(owner, ("projectName", "Original"));

        var res = await other.PutAsJsonAsync($"{Url}/{id}", Body(("projectName", "Hacked")));

        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var list = await (await owner.GetAsync($"{Url}?page=1&pageSize=10")).Json();
        list.GetProperty("items")[0].GetProperty("projectName").GetString().Should().Be("Original");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task EmptyProjectName_Returns400(string? projectName)
    {
        var c = await f.NewUserClientAsync();
        var id = await CreateAsync(c);
        var res = await c.PutAsJsonAsync($"{Url}/{id}", Body(("projectName", projectName)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("projectName").Should().BeTrue();
    }

    [Fact]
    public async Task InvalidUrl_Returns400_AndNothingChanges()
    {
        var c = await f.NewUserClientAsync();
        var id = await CreateAsync(c, ("projectName", "Original"));

        var res = await c.PutAsJsonAsync($"{Url}/{id}", Body(("projectName", "Changed"), ("projectUrl", "ftp://bad.com")));

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("projectUrl").Should().BeTrue();
        var list = await (await c.GetAsync($"{Url}?page=1&pageSize=10")).Json();
        list.GetProperty("items")[0].GetProperty("projectName").GetString().Should().Be("Original");
    }
}
