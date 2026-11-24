using System.Net;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace FreelanceRadar.Tests;

public class GetSkillsTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    private const string Url = "/api/skills";

    private static List<int> Ids(JsonElement list) =>
        list.EnumerateArray().Select(x => x.GetProperty("id").GetInt32()).ToList();

    [Fact]
    public async Task IsPublic_Returns200_WithoutToken()
    {
        var res = await f.ClientFor().GetAsync(Url);
        res.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ExcludesInactiveSkills()
    {
        var seed = await f.SeedCatalogAsync();

        var ids = Ids(await (await f.ClientFor().GetAsync(Url)).Json());

        ids.Should().Contain(new[] { seed.Alpha, seed.Zeta });
        ids.Should().NotContain(seed.Inactive);
    }

    [Fact]
    public async Task OrderedByName()
    {
        var seed = await f.SeedCatalogAsync();

        var ids = Ids(await (await f.ClientFor().GetAsync(Url)).Json());

        ids.IndexOf(seed.Alpha).Should().BeLessThan(ids.IndexOf(seed.Zeta));
    }

    [Fact]
    public async Task EachSkillCarriesItsCategories_OrderedById()
    {
        var seed = await f.SeedCatalogAsync();

        var list = await (await f.ClientFor().GetAsync(Url)).Json();

        var alpha = list.EnumerateArray().Single(x => x.GetProperty("id").GetInt32() == seed.Alpha);
        var cats = alpha.GetProperty("categories").EnumerateArray()
            .Select(c => c.GetProperty("id").GetInt32()).ToList();
        cats.Should().Equal(new[] { seed.CatA, seed.CatB }.OrderBy(x => x));

        var zeta = list.EnumerateArray().Single(x => x.GetProperty("id").GetInt32() == seed.Zeta);
        zeta.GetProperty("categories").GetArrayLength().Should().Be(1);
        zeta.GetProperty("categories")[0].GetProperty("slug").GetString().Should().Be(seed.CatASlug);
    }

    [Fact]
    public async Task FilterByCategory_ReturnsOnlyActiveSkillsOfThatCategory()
    {
        var seed = await f.SeedCatalogAsync();

        var a = Ids(await (await f.ClientFor().GetAsync($"{Url}?categoryId={seed.CatA}")).Json());
        var b = Ids(await (await f.ClientFor().GetAsync($"{Url}?categoryId={seed.CatB}")).Json());

        a.Should().BeEquivalentTo(new[] { seed.Alpha, seed.Zeta });
        b.Should().BeEquivalentTo(new[] { seed.Alpha });
    }

    [Fact]
    public async Task FilterByCategory_StillShowsAllCategoriesOfEachSkill()
    {
        var seed = await f.SeedCatalogAsync();

        var list = await (await f.ClientFor().GetAsync($"{Url}?categoryId={seed.CatB}")).Json();

        list[0].GetProperty("categories").GetArrayLength().Should().Be(2);
    }

    [Fact]
    public async Task FilterByUnknownCategory_ReturnsEmptyList()
    {
        var res = await f.ClientFor().GetAsync($"{Url}?categoryId=999999");

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        (await res.Json()).GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task NonNumericCategoryId_Returns400()
    {
        var res = await f.ClientFor().GetAsync($"{Url}?categoryId=abc");
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
