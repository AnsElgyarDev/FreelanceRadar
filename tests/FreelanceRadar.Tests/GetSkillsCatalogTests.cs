using System.Net;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace FreelanceRadar.Tests;

public class GetSkillsCatalogTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    private const string Url = "/api/skills/catalog";

    // Each group = one category object + one array of skills (works whatever the JSON property names are).
    private static (int CategoryId, List<int> SkillIds) Parts(JsonElement group)
    {
        var props = group.EnumerateObject().ToList();
        var cat = props.First(p => p.Value.ValueKind == JsonValueKind.Object).Value;
        var skills = props.First(p => p.Value.ValueKind == JsonValueKind.Array).Value;
        return (cat.GetProperty("id").GetInt32(),
                skills.EnumerateArray().Select(s => s.GetProperty("id").GetInt32()).ToList());
    }

    private async Task<List<(int CategoryId, List<int> SkillIds)>> LoadAsync() =>
        (await (await f.ClientFor().GetAsync(Url)).Json()).EnumerateArray().Select(Parts).ToList();

    [Fact]
    public async Task IsPublic_Returns200_WithoutToken()
    {
        var res = await f.ClientFor().GetAsync(Url);
        res.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GroupsAreOrderedByCategoryId()
    {
        await f.SeedCatalogAsync();

        var groups = await LoadAsync();

        groups.Select(g => g.CategoryId).Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task Group_ContainsActiveSkillsOnly_OrderedByName()
    {
        var seed = await f.SeedCatalogAsync();

        var groups = await LoadAsync();

        var a = groups.Single(g => g.CategoryId == seed.CatA);
        a.SkillIds.Should().Equal(seed.Alpha, seed.Zeta); // Alpha < Zeta, inactive skill excluded
    }

    [Fact]
    public async Task SkillInSeveralCategories_AppearsUnderEachOne()
    {
        var seed = await f.SeedCatalogAsync();

        var groups = await LoadAsync();

        groups.Single(g => g.CategoryId == seed.CatA).SkillIds.Should().Contain(seed.Alpha);
        groups.Single(g => g.CategoryId == seed.CatB).SkillIds.Should().Equal(seed.Alpha);
    }

    [Fact]
    public async Task InactiveSkill_NeverAppears()
    {
        var seed = await f.SeedCatalogAsync();

        var groups = await LoadAsync();

        groups.SelectMany(g => g.SkillIds).Should().NotContain(seed.Inactive);
    }
}
