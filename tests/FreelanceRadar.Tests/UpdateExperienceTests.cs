using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;
using static FreelanceRadar.Tests.ExperienceTestData;

namespace FreelanceRadar.Tests;

public class UpdateExperienceTests(ApiFactory f) : IClassFixture<ApiFactory>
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
            ("jobTitle", "Lead Developer"), ("companyOrClient", null), ("startDate", "2020-02-02"), ("endDate", "2023-03-03")));

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await res.Json();
        body.GetProperty("id").GetInt32().Should().Be(id);
        body.GetProperty("jobTitle").GetString().Should().Be("Lead Developer");
        body.GetProperty("companyOrClient").ValueKind.Should().Be(JsonValueKind.Null);
        body.GetProperty("startDate").GetString().Should().Be("2020-02-02");
        body.GetProperty("endDate").GetString().Should().Be("2023-03-03");

        var list = await (await c.GetAsync(Url)).Json();
        list.GetProperty("items").GetArrayLength().Should().Be(1);
        list.GetProperty("items")[0].GetProperty("jobTitle").GetString().Should().Be("Lead Developer");
    }

    [Fact]
    public async Task EndDateNull_MarksCurrentJob()
    {
        var c = await f.NewUserClientAsync();
        var id = await CreateAsync(c, ("endDate", "2023-01-01"));

        var body = await (await c.PutAsJsonAsync($"{Url}/{id}", Body(("endDate", null)))).Json();

        body.GetProperty("endDate").ValueKind.Should().Be(JsonValueKind.Null);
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
        var id = await CreateAsync(owner, ("jobTitle", "Original"));

        var res = await other.PutAsJsonAsync($"{Url}/{id}", Body(("jobTitle", "Hacked")));

        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var list = await (await owner.GetAsync(Url)).Json();
        list.GetProperty("items")[0].GetProperty("jobTitle").GetString().Should().Be("Original");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task EmptyTitle_Returns400(string? title)
    {
        var c = await f.NewUserClientAsync();
        var id = await CreateAsync(c);
        var res = await c.PutAsJsonAsync($"{Url}/{id}", Body(("jobTitle", title)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("jobTitle").Should().BeTrue();
    }

    [Fact]
    public async Task EndBeforeStart_Returns400_AndNothingChanges()
    {
        var c = await f.NewUserClientAsync();
        var id = await CreateAsync(c, ("jobTitle", "Original"));

        var res = await c.PutAsJsonAsync($"{Url}/{id}", Body(
            ("jobTitle", "Changed"), ("startDate", "2022-06-01"), ("endDate", "2022-01-01")));

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("endDate").Should().BeTrue();
        var list = await (await c.GetAsync(Url)).Json();
        list.GetProperty("items")[0].GetProperty("jobTitle").GetString().Should().Be("Original");
    }
}
