using System.Net;
using FluentAssertions;
using Xunit;
using static FreelanceRadar.Tests.PortfolioTestData;

namespace FreelanceRadar.Tests;

public class DeletePortfolioTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task WithoutToken_Returns401()
    {
        var res = await f.ClientFor().DeleteAsync($"{Url}/1");
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Existing_Returns204_AndIsGone()
    {
        var c = await f.NewUserClientAsync();
        var id = await CreateAsync(c);

        var res = await c.DeleteAsync($"{Url}/{id}");

        res.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await (await c.GetAsync(Url)).Json()).GetProperty("items").GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task DeleteTwice_SecondReturns404()
    {
        var c = await f.NewUserClientAsync();
        var id = await CreateAsync(c);
        await c.DeleteAsync($"{Url}/{id}");

        var res = await c.DeleteAsync($"{Url}/{id}");

        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UnknownId_Returns404()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.DeleteAsync($"{Url}/999999");
        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task OtherUsersRecord_Returns404_AndStillExists()
    {
        var owner = await f.NewUserClientAsync();
        var other = await f.NewUserClientAsync();
        var id = await CreateAsync(owner);

        var res = await other.DeleteAsync($"{Url}/{id}");

        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await (await owner.GetAsync(Url)).Json()).GetProperty("items").GetArrayLength().Should().Be(1);
    }

    [Fact]
    public async Task DeletingOne_KeepsTheOthers()
    {
        var c = await f.NewUserClientAsync();
        var keep = await CreateAsync(c, ("projectName", "Keep"));
        var drop = await CreateAsync(c, ("projectName", "Drop"));

        await c.DeleteAsync($"{Url}/{drop}");

        var list = await (await c.GetAsync(Url)).Json();
        list.GetProperty("items").GetArrayLength().Should().Be(1);
        list.GetProperty("items")[0].GetProperty("id").GetInt32().Should().Be(keep);
    }
}
