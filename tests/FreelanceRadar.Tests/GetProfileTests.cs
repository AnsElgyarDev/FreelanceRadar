using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace FreelanceRadar.Tests;

public class GetProfileTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    private const string Url = "/api/profile/me";

    [Fact]
    public async Task WithoutToken_Returns401()
    {
        var res = await f.ClientFor().GetAsync(Url);
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task NoProfileYet_Returns404()
    {
        var c = await f.NewUserClientAsync();

        var res = await c.GetAsync(Url);

        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await res.Json()).GetProperty("title").GetString().Should().Be("Profile not found.");
    }

    [Fact]
    public async Task AfterCreate_ReturnsProfile_WithNullsAndEmptyLists()
    {
        var c = await f.NewUserClientAsync();
        await c.PutAsJsonAsync(Url, new { fullName = "Sara Ali" });

        var res = await c.GetAsync(Url);

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await res.Json();
        body.GetProperty("fullName").GetString().Should().Be("Sara Ali");
        body.GetProperty("headline").ValueKind.ToString().Should().Be("Null");
        body.GetProperty("yearsOfExperience").ValueKind.ToString().Should().Be("Null");
        body.GetProperty("experienceLevel").ValueKind.ToString().Should().Be("Null");
        body.GetProperty("preferredBudgetType").GetString().Should().Be("Any");
        foreach (var list in new[] { "categories", "skills", "experiences", "portfolios" })
            body.GetProperty(list).GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task ReturnsCategoriesAndSkills_ThatWereSet()
    {
        var c = await f.NewUserClientAsync();
        await c.PutAsJsonAsync(Url, new { fullName = "Sara Ali" });
        await c.PutAsJsonAsync($"{Url}/categories", new { categoryIds = new[] { 1, 2 } });
        await c.PutAsJsonAsync($"{Url}/skills", new { skills = new[] { new { skillId = 1, level = "Expert", yearsOfExperience = 5 } } });

        var body = await (await c.GetAsync(Url)).Json();

        body.GetProperty("categories").GetArrayLength().Should().Be(2);
        var skill = body.GetProperty("skills")[0];
        skill.GetProperty("name").GetString().Should().Be("C#");
        skill.GetProperty("level").GetString().Should().Be("Expert");
        skill.GetProperty("yearsOfExperience").GetDecimal().Should().Be(5m);
    }

    [Fact]
    public async Task UserSeesOnlyOwnProfile()
    {
        var a = await f.NewUserClientAsync();
        var b = await f.NewUserClientAsync();
        await a.PutAsJsonAsync(Url, new { fullName = "User A" });

        (await b.GetAsync(Url)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
