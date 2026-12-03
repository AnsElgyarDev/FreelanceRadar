using System.Net;
using FluentAssertions;
using Xunit;
using static FreelanceRadar.Tests.PortfolioTestData;

namespace FreelanceRadar.Tests;

public class GetPortfoliosTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task WithoutToken_Returns401()
    {
        var res = await f.ClientFor().GetAsync(Url);
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task NoItems_ReturnsEmptyList()
    {
        var c = await f.NewUserClientAsync();

        var res = await c.GetAsync(Url);

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await res.Json();
        body.GetProperty("items").GetArrayLength().Should().Be(0);
        body.GetProperty("page").GetInt32().Should().Be(1);
        body.GetProperty("pageSize").GetInt32().Should().Be(20);
        body.GetProperty("totalCount").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task ReturnsNewestCompletedFirst_TieBrokenByNewestId()
    {
        var c = await f.NewUserClientAsync();
        await CreateAsync(c, ("projectName", "Old"), ("completedAt", "2020-01-01"));
        await CreateAsync(c, ("projectName", "SameDayFirst"), ("completedAt", "2024-05-05"));
        await CreateAsync(c, ("projectName", "SameDaySecond"), ("completedAt", "2024-05-05"));

        var list = await (await c.GetAsync(Url)).Json();

        list.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("projectName").GetString())
            .Should().Equal("SameDaySecond", "SameDayFirst", "Old");
    }

    [Fact]
    public async Task ItemsWithoutCompletedDate_AreListedLast()
    {
        var c = await f.NewUserClientAsync();
        await CreateAsync(c, ("projectName", "NoDate"), ("completedAt", null));
        await CreateAsync(c, ("projectName", "Dated"), ("completedAt", "2022-01-01"));

        var list = await (await c.GetAsync(Url)).Json();

        list.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("projectName").GetString())
            .Should().Equal("Dated", "NoDate");
    }

    [Fact]
    public async Task ReturnsOnlyOwnItems()
    {
        var a = await f.NewUserClientAsync();
        var b = await f.NewUserClientAsync();
        await CreateAsync(a);

        (await (await b.GetAsync(Url)).Json()).GetProperty("items").GetArrayLength().Should().Be(0);
        (await (await a.GetAsync(Url)).Json()).GetProperty("items").GetArrayLength().Should().Be(1);
    }
}
