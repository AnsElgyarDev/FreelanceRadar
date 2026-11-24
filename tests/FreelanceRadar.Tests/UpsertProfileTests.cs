using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace FreelanceRadar.Tests;

public class UpsertProfileTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    private const string Url = "/api/profile/me";

    [Fact]
    public async Task WithoutToken_Returns401()
    {
        var res = await f.ClientFor().PutAsJsonAsync(Url, TestData.Profile());
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task FirstPut_Returns201_SecondPut_Returns200_SameProfileId()
    {
        var c = await f.NewUserClientAsync();

        var first = await c.PutAsJsonAsync(Url, TestData.Profile());
        var second = await c.PutAsJsonAsync(Url, TestData.Profile(("fullName", "Changed Name")));

        first.StatusCode.Should().Be(HttpStatusCode.Created);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        var b1 = await first.Json();
        var b2 = await second.Json();
        b2.GetProperty("id").GetInt32().Should().Be(b1.GetProperty("id").GetInt32());
        b2.GetProperty("fullName").GetString().Should().Be("Changed Name");
    }

    [Fact]
    public async Task OnlyFullName_UnknownFieldsAreNull_BudgetTypeDefaultsToAny()
    {
        var c = await f.NewUserClientAsync();

        var body = await (await c.PutAsJsonAsync(Url, new { fullName = "Only Name" })).Json();

        body.GetProperty("headline").ValueKind.ToString().Should().Be("Null");
        body.GetProperty("experienceLevel").ValueKind.ToString().Should().Be("Null");
        body.GetProperty("yearsOfExperience").ValueKind.ToString().Should().Be("Null");
        body.GetProperty("preferredBudgetType").GetString().Should().Be("Any");
    }

    [Fact]
    public async Task InactiveUser_FirstPut_Returns401()
    {
        var c = f.ClientFor(await f.CreateUserAsync(active: false));
        var res = await c.PutAsJsonAsync(Url, TestData.Profile());
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task TwoUsers_HaveSeparateProfiles()
    {
        var a = await f.NewUserClientAsync();
        var b = await f.NewUserClientAsync();

        await a.PutAsJsonAsync(Url, TestData.Profile(("fullName", "User A")));
        await b.PutAsJsonAsync(Url, TestData.Profile(("fullName", "User B")));

        (await (await a.GetAsync(Url)).Json()).GetProperty("fullName").GetString().Should().Be("User A");
        (await (await b.GetAsync(Url)).Json()).GetProperty("fullName").GetString().Should().Be("User B");
    }

    // ------------------------------------------------ validation (400)
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task FullName_Required(string? name)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, TestData.Profile(("fullName", name)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("fullName").Should().BeTrue();
    }

    [Theory]
    [InlineData("fullName", 101)]
    [InlineData("headline", 151)]
    [InlineData("bio", 2001)]
    [InlineData("country", 101)]
    public async Task TextFields_TooLong_Returns400(string field, int length)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, TestData.Profile((field, new string('a', length))));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn(field).Should().BeTrue();
    }

    [Theory]
    [InlineData("fullName", 100)]
    [InlineData("headline", 150)]
    [InlineData("bio", 2000)]
    [InlineData("country", 100)]
    public async Task TextFields_AtMaxLength_Accepted(string field, int length)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, TestData.Profile((field, new string('a', length))));
        res.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(61)]
    public async Task Years_OutOfRange_Returns400(int years)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, TestData.Profile(("yearsOfExperience", years)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("yearsOfExperience").Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(60)]
    public async Task Years_Boundaries_Accepted(int years)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, TestData.Profile(("yearsOfExperience", years)));
        res.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Theory]
    [InlineData("mid")]
    [InlineData("SENIOR")]
    [InlineData("Lead")]
    public async Task ExperienceLevel_InvalidOrWrongCase_Returns400(string level)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, TestData.Profile(("experienceLevel", level)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("experienceLevel").Should().BeTrue();
    }

    [Theory]
    [InlineData("Junior")]
    [InlineData("Mid")]
    [InlineData("Senior")]
    [InlineData("Expert")]
    public async Task ExperienceLevel_Valid_ReturnedAsString(string level)
    {
        var c = await f.NewUserClientAsync();
        var body = await (await c.PutAsJsonAsync(Url, TestData.Profile(("experienceLevel", level)))).Json();
        body.GetProperty("experienceLevel").GetString().Should().Be(level);
    }

    [Fact]
    public async Task PreferredBudgetType_Invalid_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, TestData.Profile(("preferredBudgetType", "Free")));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("preferredBudgetType").Should().BeTrue();
    }

    [Theory]
    [InlineData("Any")]
    [InlineData("Fixed")]
    [InlineData("Hourly")]
    public async Task PreferredBudgetType_Valid(string type)
    {
        var c = await f.NewUserClientAsync();
        var body = await (await c.PutAsJsonAsync(Url, TestData.Profile(("preferredBudgetType", type)))).Json();
        body.GetProperty("preferredBudgetType").GetString().Should().Be(type);
    }

    [Fact]
    public async Task Budget_MinGreaterThanMax_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, TestData.Profile(
            ("preferredBudgetMin", 2000), ("preferredBudgetMax", 500), ("preferredCurrency", "USD")));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("preferredBudgetMin").Should().BeTrue();
    }

    [Fact]
    public async Task Budget_MinEqualsMax_Accepted()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, TestData.Profile(
            ("preferredBudgetMin", 500), ("preferredBudgetMax", 500), ("preferredCurrency", "USD")));
        res.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Budget_Negative_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, TestData.Profile(("preferredBudgetMin", -1), ("preferredCurrency", "USD")));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("preferredBudgetMin").Should().BeTrue();
    }

    [Fact]
    public async Task Budget_MoreThanTwoDecimals_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, TestData.Profile(("preferredBudgetMax", 10.123m), ("preferredCurrency", "USD")));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("preferredBudgetMax").Should().BeTrue();
    }

    [Fact]
    public async Task Budget_WithoutCurrency_Returns400()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, TestData.Profile(("preferredBudgetMin", 500)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("preferredCurrency").Should().BeTrue();
    }

    [Theory]
    [InlineData("US")]
    [InlineData("USDD")]
    [InlineData("U5D")]
    [InlineData("12$")]
    public async Task Currency_Invalid_Returns400(string currency)
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, TestData.Profile(("preferredCurrency", currency)));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Json()).HasErrorOn("preferredCurrency").Should().BeTrue();
    }

    [Fact]
    public async Task Currency_LowerCase_SavedUpperCase()
    {
        var c = await f.NewUserClientAsync();
        var body = await (await c.PutAsJsonAsync(Url, TestData.Profile(
            ("preferredBudgetMin", 100), ("preferredCurrency", "egp")))).Json();
        body.GetProperty("preferredCurrency").GetString().Should().Be("EGP");
    }

    [Fact]
    public async Task CurrencyWithoutBudget_Accepted()
    {
        var c = await f.NewUserClientAsync();
        var res = await c.PutAsJsonAsync(Url, TestData.Profile(("preferredCurrency", "USD")));
        res.StatusCode.Should().Be(HttpStatusCode.Created);
    }
}
