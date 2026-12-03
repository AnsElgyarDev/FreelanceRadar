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
        var body = await res.Json();

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        body.GetProperty("items").GetArrayLength().Should().Be(0);
        body.GetProperty("page").GetInt32().Should().Be(1);
        body.GetProperty("pageSize").GetInt32().Should().Be(20);
        body.GetProperty("totalCount").GetInt32().Should().Be(0);
        body.GetProperty("totalPages").GetInt32().Should().Be(0);
        body.GetProperty("hasNextPage").GetBoolean().Should().BeFalse();
        body.GetProperty("hasPreviousPage").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task ReturnsNewestFirst_ByStartDate()
    {
        var c = await f.NewUserClientAsync();
        await CreateAsync(c, ("jobTitle", "Old"), ("startDate", "2018-01-01"));
        await CreateAsync(c, ("jobTitle", "Newest"), ("startDate", "2024-01-01"));
        await CreateAsync(c, ("jobTitle", "Middle"), ("startDate", "2021-01-01"));

        var response = await c.GetAsync($"{Url}?page=1&pageSize=20");
        var list = await response.Json();

        list.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("jobTitle").GetString())
            .Should().Equal("Newest", "Middle", "Old");
    }

    [Fact]
    public async Task ReturnsOnlyOwnExperiences()
    {
        var a = await f.NewUserClientAsync();
        var b = await f.NewUserClientAsync();
        await CreateAsync(a, ("jobTitle", "A job"));

        (await (await b.GetAsync(Url)).Json()).GetProperty("totalCount").GetInt32().Should().Be(0);
        (await (await a.GetAsync(Url)).Json()).GetProperty("totalCount").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task PaginatesOwnExperiencesWithSharedPageMetadata()
    {
        var c = await f.NewUserClientAsync();
        await CreateAsync(c, ("jobTitle", "Newest"), ("startDate", "2024-01-01"));
        await CreateAsync(c, ("jobTitle", "Middle"), ("startDate", "2022-01-01"));
        await CreateAsync(c, ("jobTitle", "Oldest"), ("startDate", "2020-01-01"));

        var firstResponse = await c.GetAsync($"{Url}?page=1&pageSize=2");
        var first = await firstResponse.Json();
        var secondResponse = await c.GetAsync($"{Url}?page=2&pageSize=2");
        var second = await secondResponse.Json();

        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        first.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("jobTitle").GetString())
            .Should().Equal("Newest", "Middle");
        first.GetProperty("totalCount").GetInt32().Should().Be(3);
        first.GetProperty("totalPages").GetInt32().Should().Be(2);
        first.GetProperty("hasNextPage").GetBoolean().Should().BeTrue();
        first.GetProperty("hasPreviousPage").GetBoolean().Should().BeFalse();
        second.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("jobTitle").GetString())
            .Should().Equal("Oldest");
        second.GetProperty("hasNextPage").GetBoolean().Should().BeFalse();
        second.GetProperty("hasPreviousPage").GetBoolean().Should().BeTrue();
    }

    [Theory]
    [InlineData("?page=0", "page")]
    [InlineData("?pageSize=101", "pageSize")]
    [InlineData("?page=2147483647&pageSize=100", "page")]
    public async Task InvalidPaginationReturnsSharedFieldErrors(string query, string field)
    {
        var c = await f.NewUserClientAsync();

        var response = await c.GetAsync($"{Url}{query}");
        var body = await response.Json();

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.HasErrorOn(field).Should().BeTrue();
    }
}
