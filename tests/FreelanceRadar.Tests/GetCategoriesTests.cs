using System.Net;
using FluentAssertions;
using Xunit;

namespace FreelanceRadar.Tests;

public class GetCategoriesTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    private const string Url = "/api/categories";

    [Fact]
    public async Task IsPublic_Returns200_WithoutToken()
    {
        var res = await f.ClientFor().GetAsync(Url);
        res.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ReturnsOrderedById_WithIdNameSlug()
    {
        await f.SeedCatalogAsync();

        var list = await (await f.ClientFor().GetAsync(Url)).Json();

        list.GetArrayLength().Should().BeGreaterThan(0);
        var ids = list.EnumerateArray().Select(x => x.GetProperty("id").GetInt32()).ToList();
        ids.Should().BeInAscendingOrder();
        foreach (var c in list.EnumerateArray())
        {
            c.GetProperty("name").GetString().Should().NotBeNullOrWhiteSpace();
            c.GetProperty("slug").GetString().Should().NotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public async Task IncludesNewlyAddedCategories()
    {
        var seed = await f.SeedCatalogAsync();

        var list = await (await f.ClientFor().GetAsync(Url)).Json();

        var slugs = list.EnumerateArray().Select(x => x.GetProperty("slug").GetString()).ToList();
        slugs.Should().Contain(new[] { seed.CatASlug, seed.CatBSlug });
    }

    [Fact]
    public async Task AlsoWorksWithToken()
    {
        var c = await f.NewUserClientAsync();
        (await c.GetAsync(Url)).StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
