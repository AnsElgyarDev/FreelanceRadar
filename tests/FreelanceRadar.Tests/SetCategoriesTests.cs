using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace FreelanceRadar.Tests;

public class SetCategoriesTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    private const string Url = "/api/profile/me/categories";

    private static int[] Ids(System.Text.Json.JsonElement list) =>
        list.EnumerateArray().Select(x => x.GetProperty("id").GetInt32()).ToArray();

    [Fact]
    public async Task WithoutToken_Returns401()
    {
        var res = await f.ClientFor().PutAsJsonAsync(Url, new { categoryIds = new[] { 1 } });
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task InactiveUser_Returns401()
    {
        var c = f.ClientFor(await f.CreateUserAsync(active: false));
        var res = await c.PutAsJsonAsync(Url, new { categoryIds = new[] { 1 } });
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task MissingCategoryIds_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, new { });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("categoryIds").Should().BeTrue();
    }

    [Fact]
    public async Task ValidIds_Returns200_WithCategories()
    {
        var c = await f.NewUserClientAsync();

        var res = await c.PutAsJsonAsync(Url, new { categoryIds = new[] { 1, 3 } });

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        Ids(await res.Json()).Should().Equal(1, 3);
    }

    [Fact]
    public async Task ReplacesWholeSet_AddsNew_RemovesMissing()
    {
        var c = await f.NewUserClientAsync();
        await c.PutAsJsonAsync(Url, new { categoryIds = new[] { 1, 2 } });

        var res = await c.PutAsJsonAsync(Url, new { categoryIds = new[] { 2, 3 } });

        Ids(await res.Json()).Should().Equal(2, 3);
    }

    [Fact]
    public async Task SameRequestTwice_IsIdempotent()
    {
        var c = await f.NewUserClientAsync();
        var payload = new { categoryIds = new[] { 1, 2 } };

        var first = await (await c.PutAsJsonAsync(Url, payload)).Json();
        var second = await (await c.PutAsJsonAsync(Url, payload)).Json();

        Ids(second).Should().Equal(Ids(first));
    }

    [Fact]
    public async Task EmptyList_ClearsAll()
    {
        var c = await f.NewUserClientAsync();
        await c.PutAsJsonAsync(Url, new { categoryIds = new[] { 1, 2 } });

        var res = await c.PutAsJsonAsync(Url, new { categoryIds = Array.Empty<int>() });

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        (await res.Json()).GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task DuplicateIds_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, new { categoryIds = new[] { 1, 1 } });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("categoryIds").Should().BeTrue();
    }

    [Fact]
    public async Task UnknownId_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, new { categoryIds = new[] { 1, 999 } });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("categoryIds").Should().BeTrue();
    }

    [Fact]
    public async Task MoreThan20_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, new { categoryIds = Enumerable.Range(1, 21).ToArray() });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("categoryIds").Should().BeTrue();
    }

    [Fact]
    public async Task InvalidRequest_DoesNotChangeExistingCategories()
    {
        var c = await f.NewUserClientAsync();
        await c.PutAsJsonAsync(Url, new { categoryIds = new[] { 1 } });

        await c.PutAsJsonAsync(Url, new { categoryIds = new[] { 2, 999 } });
        var after = await c.PutAsJsonAsync(Url, new { categoryIds = new[] { 1 } });

        Ids(await after.Json()).Should().Equal(1);
    }

    [Fact]
    public async Task UsersDoNotAffectEachOther()
    {
        var a = await f.NewUserClientAsync();
        var b = await f.NewUserClientAsync();
        await a.PutAsJsonAsync(Url, new { categoryIds = new[] { 1, 2 } });

        var res = await b.PutAsJsonAsync(Url, new { categoryIds = new[] { 3 } });
        var aAgain = await a.PutAsJsonAsync(Url, new { categoryIds = new[] { 1, 2 } });

        Ids(await res.Json()).Should().Equal(3);
        Ids(await aAgain.Json()).Should().Equal(1, 2);
    }
}
