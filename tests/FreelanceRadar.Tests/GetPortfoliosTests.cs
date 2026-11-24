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
        (await res.Json()).GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task ReturnsNewestCompletedFirst_TieBrokenByNewestId()
    {
        var c = await f.NewUserClientAsync();
        await CreateAsync(c, ("title", "Old"), ("completedAt", "2020-01-01"));
        await CreateAsync(c, ("title", "SameDayFirst"), ("completedAt", "2024-05-05"));
        await CreateAsync(c, ("title", "SameDaySecond"), ("completedAt", "2024-05-05"));

        var list = await (await c.GetAsync(Url)).Json();

        list.EnumerateArray().Select(x => x.GetProperty("title").GetString())
            .Should().Equal("SameDaySecond", "SameDayFirst", "Old");
    }

    [Fact]
    public async Task ItemsWithoutCompletedDate_AreListedLast()
    {
        var c = await f.NewUserClientAsync();
        await CreateAsync(c, ("title", "NoDate"), ("completedAt", null));
        await CreateAsync(c, ("title", "Dated"), ("completedAt", "2022-01-01"));

        var list = await (await c.GetAsync(Url)).Json();

        list.EnumerateArray().Select(x => x.GetProperty("title").GetString())
            .Should().Equal("Dated", "NoDate");
    }

    [Fact]
    public async Task ReturnsOnlyOwnItems()
    {
        var a = await f.NewUserClientAsync();
        var b = await f.NewUserClientAsync();
        await CreateAsync(a);

        (await (await b.GetAsync(Url)).Json()).GetArrayLength().Should().Be(0);
        (await (await a.GetAsync(Url)).Json()).GetArrayLength().Should().Be(1);
    }
}
