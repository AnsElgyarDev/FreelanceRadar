using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace FreelanceRadar.Tests;

public class SetSkillsTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    private const string Url = "/api/profile/me/skills";

    private static object Skill(int id, string? level = "Advanced", int? years = 3) =>
        new { skillId = id, level, yearsOfExperience = years };

    private static object Body(params object[] skills) => new { skills };

    [Fact]
    public async Task WithoutToken_Returns401()
    {
        var res = await f.ClientFor().PutAsJsonAsync(Url, Body(Skill(1)));
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task InactiveUser_Returns401()
    {
        var c = f.ClientFor(await f.CreateUserAsync(active: false));
        var res = await c.PutAsJsonAsync(Url, Body(Skill(1)));
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task MissingSkills_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, new { });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("skills").Should().BeTrue();
    }

    [Fact]
    public async Task ValidSkills_Returns200_WithNameLevelYears()
    {
        var c = await f.NewUserClientAsync();

        var res = await c.PutAsJsonAsync(Url, Body(Skill(1, "Expert", 5), Skill(2, "Beginner", 1)));

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await res.Json();
        list.GetArrayLength().Should().Be(2);
        var csharp = list.EnumerateArray().Single(x => x.GetProperty("skillId").GetInt32() == 1);
        csharp.GetProperty("name").GetString().Should().Be("C#");
        csharp.GetProperty("level").GetString().Should().Be("Expert");
        csharp.GetProperty("yearsOfExperience").GetDecimal().Should().Be(5m);
    }

    [Fact]
    public async Task NullLevelAndYears_ReturnedAsNull()
    {
        var c = await f.NewUserClientAsync();

        var list = await (await c.PutAsJsonAsync(Url, Body(Skill(1, null, null)))).Json();

        list[0].GetProperty("level").ValueKind.Should().Be(JsonValueKind.Null);
        list[0].GetProperty("yearsOfExperience").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task ReplacesWholeSet_UpdatesExisting_RemovesMissing()
    {
        var c = await f.NewUserClientAsync();
        await c.PutAsJsonAsync(Url, Body(Skill(1, "Beginner", 1), Skill(2, "Beginner", 1)));

        var res = await c.PutAsJsonAsync(Url, Body(Skill(1, "Expert", 5), Skill(3, "Intermediate", 2)));

        var list = await res.Json();
        list.GetArrayLength().Should().Be(2);
        list.EnumerateArray().Select(x => x.GetProperty("skillId").GetInt32()).Should().BeEquivalentTo(new[] { 1, 3 });
        var csharp = list.EnumerateArray().Single(x => x.GetProperty("skillId").GetInt32() == 1);
        csharp.GetProperty("level").GetString().Should().Be("Expert");
        csharp.GetProperty("yearsOfExperience").GetDecimal().Should().Be(5m);
    }

    [Fact]
    public async Task SameRequestTwice_IsIdempotent()
    {
        var c = await f.NewUserClientAsync();
        var payload = Body(Skill(1, "Expert", 5), Skill(2, "Advanced", 3));

        await c.PutAsJsonAsync(Url, payload);
        var second = await (await c.PutAsJsonAsync(Url, payload)).Json();

        second.GetArrayLength().Should().Be(2);
    }

    [Fact]
    public async Task EmptyList_ClearsAll()
    {
        var c = await f.NewUserClientAsync();
        await c.PutAsJsonAsync(Url, Body(Skill(1)));

        var res = await c.PutAsJsonAsync(Url, Body());

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        (await res.Json()).GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task DuplicateSkillIds_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, Body(Skill(1), Skill(1, "Expert")));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("skills").Should().BeTrue();
    }

    [Fact]
    public async Task UnknownSkill_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, Body(Skill(999999)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("skills").Should().BeTrue();
    }

    [Fact]
    public async Task InactiveSkill_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, Body(Skill(f.InactiveSkillId)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("skills").Should().BeTrue();
    }

    [Fact]
    public async Task SkillIdZero_Returns400_OnItemField()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, Body(Skill(0)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("skills[0].skillId").Should().BeTrue();
    }

    [Theory]
    [InlineData("expert")]
    [InlineData("Master")]
    [InlineData("Mid")]
    public async Task InvalidLevel_Returns400(string level)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, Body(Skill(1, level)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("skills[0].level").Should().BeTrue();
    }

    [Theory]
    [InlineData("Beginner")]
    [InlineData("Intermediate")]
    [InlineData("Advanced")]
    [InlineData("Expert")]
    public async Task ValidLevels_Accepted(string level)
    {
        var c = await f.NewUserClientAsync();
        var list = await (await c.PutAsJsonAsync(Url, Body(Skill(1, level)))).Json();
        list[0].GetProperty("level").GetString().Should().Be(level);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(61)]
    public async Task YearsOutOfRange_Returns400(int years)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, Body(Skill(1, "Advanced", years)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("skills[0].yearsOfExperience").Should().BeTrue();
    }

    [Fact]
    public async Task MoreThan100Skills_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var many = Enumerable.Range(1, 101).Select(i => Skill(1 + i % 3)).ToArray();
        var res = await c.PutAsJsonAsync(Url, new { skills = many });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("skills").Should().BeTrue();
    }

    [Fact]
    public async Task InvalidRequest_DoesNotChangeExistingSkills()
    {
        var c = await f.NewUserClientAsync();
        await c.PutAsJsonAsync(Url, Body(Skill(1, "Expert", 5)));

        await c.PutAsJsonAsync(Url, Body(Skill(2), Skill(999)));
        var after = await (await c.PutAsJsonAsync(Url, Body(Skill(1, "Expert", 5)))).Json();

        after.GetArrayLength().Should().Be(1);
        after[0].GetProperty("skillId").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task UsersDoNotAffectEachOther()
    {
        var a = await f.NewUserClientAsync();
        var b = await f.NewUserClientAsync();
        await a.PutAsJsonAsync(Url, Body(Skill(1), Skill(2)));

        var bList = await (await b.PutAsJsonAsync(Url, Body(Skill(3)))).Json();
        var aList = await (await a.PutAsJsonAsync(Url, Body(Skill(1), Skill(2)))).Json();

        bList.GetArrayLength().Should().Be(1);
        aList.GetArrayLength().Should().Be(2);
    }
}
