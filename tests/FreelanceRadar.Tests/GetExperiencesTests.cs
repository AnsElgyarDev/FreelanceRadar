using System.Net;
using FluentAssertions;
using Xunit;
using static FreelanceRadar.Tests.ExperienceTestData;

namespace FreelanceRadar.Tests;

public class GetExperiencesTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task WithoutToken_Returns401()
    {
        var res = await f.ClientFor().GetAsync(Url);
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task NoExperiences_ReturnsEmptyList()
    {
        var c = await f.NewUserClientAsync();

        var res = await c.GetAsync(Url);

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        (await res.Json()).GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task ReturnsNewestFirst_ByStartDate()
    {
        var c = await f.NewUserClientAsync();
        await CreateAsync(c, ("jobTitle", "Old"), ("startDate", "2018-01-01"));
        await CreateAsync(c, ("jobTitle", "Newest"), ("startDate", "2024-01-01"));
        await CreateAsync(c, ("jobTitle", "Middle"), ("startDate", "2021-01-01"));

        var list = await (await c.GetAsync(Url)).Json();

        list.EnumerateArray().Select(x => x.GetProperty("jobTitle").GetString())
            .Should().Equal("Newest", "Middle", "Old");
    }

    [Fact]
    public async Task ReturnsOnlyOwnExperiences()
    {
        var a = await f.NewUserClientAsync();
        var b = await f.NewUserClientAsync();
        await CreateAsync(a, ("jobTitle", "A job"));

        (await (await b.GetAsync(Url)).Json()).GetArrayLength().Should().Be(0);
        (await (await a.GetAsync(Url)).Json()).GetArrayLength().Should().Be(1);
    }
}
