using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FreelanceRadar.Data;
using FreelanceRadar.Models;
using Microsoft.EntityFrameworkCore;

namespace FreelanceRadar.Tests;

public sealed class ProfileCatalogSkillsRegressionTests(RegressionApiFactory factory)
    : IClassFixture<RegressionApiFactory>
{
    private const string ProfileUrl = "/api/profile/me";
    private const string CategoriesUrl = "/api/categories";
    private const string SkillsUrl = "/api/skills";
    private const string SkillsUpdateUrl = "/api/profile/me/skills";
    private const string CategoriesUpdateUrl = "/api/profile/me/categories";

    [Fact]
    public async Task CatalogEndpoints_ArePublicAndReturnSeededCatalog()
    {
        using var client = factory.CreateClient();

        var categoriesResponse = await client.GetAsync(CategoriesUrl);
        var skillsResponse = await client.GetAsync(SkillsUrl);
        var groupedResponse = await client.GetAsync("/api/skills/catalog");

        Assert.Equal(HttpStatusCode.OK, categoriesResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, skillsResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, groupedResponse.StatusCode);

        var categories = await categoriesResponse.Content.ReadFromJsonAsync<JsonElement>();
        var categoryNames = categories.EnumerateArray()
            .Select(item => item.GetProperty("name").GetString())
            .ToArray();
        Assert.Equal(
            new[]
            {
                "Web Development", "Mobile Development", "Backend / API", "Data & AI",
                "UI/UX & Design", "DevOps & Cloud", "Writing & Translation", "Marketing & SEO", "Other"
            },
            categoryNames);

        var skills = await skillsResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(skills.EnumerateArray(), item => item.GetProperty("name").GetString() == "C#");
        Assert.Contains(skills.EnumerateArray(), item => item.GetProperty("name").GetString() == "ASP.NET Core");
        Assert.DoesNotContain(skills.EnumerateArray(), item => item.GetProperty("name").GetString() == "Unknown Skill");

        var grouped = await groupedResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(9, grouped.GetArrayLength());
        var backend = grouped.EnumerateArray()
            .Single(group => group.GetProperty("category").GetProperty("id").GetInt32() == 3);
        Assert.Contains(backend.GetProperty("skills").EnumerateArray(),
            item => item.GetProperty("name").GetString() == "C#");
    }

    [Fact]
    public async Task SkillsCatalog_FilterByCategoryReturnsActiveSkillsAndFullCategoryMetadata()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"{SkillsUrl}?categoryId=3");
        var emptyResponse = await client.GetAsync($"{SkillsUrl}?categoryId=999999");
        var malformedResponse = await client.GetAsync($"{SkillsUrl}?categoryId=abc");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var skills = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(skills.EnumerateArray(), skill => skill.GetProperty("name").GetString() == "C#");
        Assert.Contains(skills.EnumerateArray(), skill => skill.GetProperty("name").GetString() == "ASP.NET Core");
        var aspNet = skills.EnumerateArray()
            .Single(skill => skill.GetProperty("name").GetString() == "ASP.NET Core");
        Assert.Equal(2, aspNet.GetProperty("categories").GetArrayLength());
        Assert.Equal(HttpStatusCode.OK, emptyResponse.StatusCode);
        Assert.Equal(0, (await emptyResponse.Content.ReadFromJsonAsync<JsonElement>()).GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, malformedResponse.StatusCode);
    }

    [Fact]
    public async Task GetProfile_RequiresJwtAndReturnsNotFoundWhenUserHasNoProfile()
    {
        using var anonymous = factory.CreateClient();
        var unauthorized = await anonymous.GetAsync(ProfileUrl);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        var account = await factory.CreateDatabaseUserAsync("no-profile");
        var login = await factory.LoginAsync(account.Email, account.Password);
        using var client = factory.AuthenticatedClient(login.Token);
        var missing = await client.GetAsync(ProfileUrl);

        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        var body = await missing.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Profile not found.", body.GetProperty("title").GetString());
    }

    [Fact]
    public async Task ProfileUpsert_CreatesThenUpdatesAndReturnsPersistedFields()
    {
        var account = await factory.CreateDatabaseUserAsync("alice");
        var login = await factory.LoginAsync(account.Email, account.Password);
        using var client = factory.AuthenticatedClient(login.Token);

        var created = await client.PutAsJsonAsync(ProfileUrl, ProfileRequest());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var createdBody = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Alice Regression", createdBody.GetProperty("fullName").GetString());
        Assert.Equal("Senior .NET Backend Developer", createdBody.GetProperty("headline").GetString());
        Assert.Equal("Cairo", createdBody.GetProperty("city").GetString());
        Assert.Equal("Africa/Cairo", createdBody.GetProperty("timeZone").GetString());
        Assert.Equal("https://example.test/linkedin", createdBody.GetProperty("linkedInUrl").GetString());
        Assert.Equal("Expert", createdBody.GetProperty("experienceLevel").GetString());
        Assert.Equal("Remote", createdBody.GetProperty("preferredWorkType").GetString());
        Assert.Equal("Fixed", createdBody.GetProperty("preferredBudgetType").GetString());
        Assert.Equal(20, createdBody.GetProperty("profileCompletionPercentage").GetInt32());

        var updateRequest = ProfileRequest();
        updateRequest["fullName"] = "Alice Regression Updated";
        updateRequest["city"] = null;
        var updated = await client.PutAsJsonAsync(ProfileUrl, updateRequest);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var updatedBody = await updated.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Alice Regression Updated", updatedBody.GetProperty("fullName").GetString());
        Assert.Equal(JsonValueKind.Null, updatedBody.GetProperty("city").ValueKind);

        var read = await client.GetAsync(ProfileUrl);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        var readBody = await read.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Alice Regression Updated", readBody.GetProperty("fullName").GetString());
    }

    [Theory]
    [InlineData("missing-name", "fullName")]
    [InlineData("long-name", "fullName")]
    [InlineData("long-headline", "headline")]
    [InlineData("long-bio", "bio")]
    [InlineData("long-country", "country")]
    [InlineData("long-city", "city")]
    [InlineData("long-phone", "phoneNumber")]
    [InlineData("invalid-additional-email", "additionalEmail")]
    [InlineData("invalid-linkedin-url", "linkedInUrl")]
    [InlineData("invalid-github-url", "gitHubUrl")]
    [InlineData("invalid-portfolio-url", "portfolioWebsiteUrl")]
    [InlineData("negative-years", "yearsOfExperience")]
    [InlineData("years-over-60", "yearsOfExperience")]
    [InlineData("years-too-precise", "yearsOfExperience")]
    [InlineData("invalid-experience-level", "experienceLevel")]
    [InlineData("invalid-availability", "availability")]
    [InlineData("invalid-work-type", "preferredWorkType")]
    [InlineData("invalid-budget-type", "preferredBudgetType")]
    [InlineData("negative-budget", "preferredBudgetMin")]
    [InlineData("budget-too-precise", "preferredBudgetMin")]
    [InlineData("budget-too-large", "preferredBudgetMin")]
    [InlineData("inverted-budget-range", "preferredBudgetMin")]
    [InlineData("invalid-currency", "preferredCurrency")]
    [InlineData("budget-without-currency", "preferredCurrency")]
    public async Task ProfileUpsert_InvalidValuesReturnFieldErrors(string scenario, string expectedField)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var request = ProfileRequest();
        ApplyInvalidProfileValue(request, scenario);

        var response = await client.PutAsJsonAsync(ProfileUrl, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty(expectedField, out _));
    }

    [Theory]
    [InlineData("fullName", 101)]
    [InlineData("headline", 151)]
    [InlineData("bio", 2001)]
    [InlineData("country", 101)]
    [InlineData("city", 101)]
    [InlineData("timeZone", 101)]
    [InlineData("phoneNumber", 31)]
    public async Task ProfileUpsert_OverlongTextReturnsFieldError(string field, int length)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var request = ProfileRequest();
        request[field] = new string('x', length);

        var response = await client.PutAsJsonAsync(ProfileUrl, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task ProfileAndCategories_AreScopedToAuthenticatedAliceAndBob()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);

        var aliceProfile = await aliceClient.GetAsync(ProfileUrl);
        var bobProfile = await bobClient.GetAsync(ProfileUrl);
        Assert.Equal(HttpStatusCode.OK, aliceProfile.StatusCode);
        Assert.Equal(HttpStatusCode.OK, bobProfile.StatusCode);
        var aliceBody = await aliceProfile.Content.ReadFromJsonAsync<JsonElement>();
        var bobBody = await bobProfile.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Alice Regression", aliceBody.GetProperty("fullName").GetString());
        Assert.Equal("Bob Regression", bobBody.GetProperty("fullName").GetString());
        Assert.NotEqual(aliceBody.GetProperty("id").GetInt32(), bobBody.GetProperty("id").GetInt32());

        var aliceSet = await aliceClient.PutAsJsonAsync(CategoriesUpdateUrl, new { categoryIds = new[] { 1, 3 } });
        var bobSet = await bobClient.PutAsJsonAsync(CategoriesUpdateUrl, new { categoryIds = new[] { 2 } });
        Assert.Equal(HttpStatusCode.OK, aliceSet.StatusCode);
        Assert.Equal(HttpStatusCode.OK, bobSet.StatusCode);
        Assert.Equal(new[] { 1, 3 }, CategoryIds(await aliceSet.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Equal(new[] { 2 }, CategoryIds(await bobSet.Content.ReadFromJsonAsync<JsonElement>()));

        var aliceAfter = await (await aliceClient.GetAsync(ProfileUrl)).Content.ReadFromJsonAsync<JsonElement>();
        var bobAfter = await (await bobClient.GetAsync(ProfileUrl)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(new[] { 1, 3 }, CategoryIds(aliceAfter.GetProperty("categories")));
        Assert.Equal(new[] { 2 }, CategoryIds(bobAfter.GetProperty("categories")));
    }

    [Theory]
    [InlineData("missing-list", "categoryIds")]
    [InlineData("null-list", "categoryIds")]
    [InlineData("duplicate-id", "categoryIds")]
    [InlineData("unknown-id", "categoryIds")]
    [InlineData("over-20-items", "categoryIds")]
    public async Task SetCategories_InvalidBodyReturnsFieldErrors(string scenario, string expectedField)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        HttpResponseMessage response;

        if (scenario == "missing-list")
        {
            response = await client.PutAsJsonAsync(CategoriesUpdateUrl, new { });
        }
        else
        {
            var ids = scenario switch
            {
                "null-list" => null,
                "duplicate-id" => new[] { 1, 1 },
                "unknown-id" => new[] { 999999 },
                "over-20-items" => Enumerable.Range(1, 21).ToArray(),
                _ => Array.Empty<int>()
            };
            response = await client.PutAsJsonAsync(CategoriesUpdateUrl, new { categoryIds = ids });
        }

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty(expectedField, out _));
    }

    [Fact]
    public async Task SetCategories_ReplacesIdempotentlyAndEmptyListClears()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var first = await client.PutAsJsonAsync(CategoriesUpdateUrl, new { categoryIds = new[] { 1, 3 } });
        var same = await client.PutAsJsonAsync(CategoriesUpdateUrl, new { categoryIds = new[] { 1, 3 } });
        var replaced = await client.PutAsJsonAsync(CategoriesUpdateUrl, new { categoryIds = new[] { 2 } });
        var cleared = await client.PutAsJsonAsync(CategoriesUpdateUrl, new { categoryIds = Array.Empty<int>() });

        Assert.All(new[] { first, same, replaced, cleared }, response =>
            Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Equal(new[] { 1, 3 }, CategoryIds(await first.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Equal(new[] { 1, 3 }, CategoryIds(await same.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Equal(new[] { 2 }, CategoryIds(await replaced.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Empty(CategoryIds(await cleared.Content.ReadFromJsonAsync<JsonElement>()));
    }

    [Theory]
    [InlineData("missing-list", "skills")]
    [InlineData("null-list", "skills")]
    [InlineData("null-item", "skills[0]")]
    [InlineData("duplicate-id", "skills")]
    [InlineData("unknown-id", "skills")]
    [InlineData("inactive-id", "skills")]
    [InlineData("zero-id", "skills[0].skillId")]
    [InlineData("invalid-level-lowercase", "skills[0].level")]
    [InlineData("invalid-level-unknown", "skills[0].level")]
    [InlineData("negative-years", "skills[0].yearsOfExperience")]
    [InlineData("years-over-60", "skills[0].yearsOfExperience")]
    [InlineData("years-too-precise", "skills[0].yearsOfExperience")]
    [InlineData("over-100-items", "skills")]
    public async Task SetSkills_InvalidBodyReturnsFieldErrors(string scenario, string expectedField)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var request = await InvalidSkillsRequestAsync(scenario);
        var response = await client.PutAsJsonAsync(SkillsUpdateUrl, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty(expectedField, out _));
    }

    [Theory]
    [InlineData("Beginner")]
    [InlineData("Intermediate")]
    [InlineData("Advanced")]
    [InlineData("Expert")]
    public async Task SetSkills_AcceptsSupportedLevelsAndPersistsSkillDetails(string level)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PutAsJsonAsync(SkillsUpdateUrl, new
        {
            skills = new[] { Skill(3, level, 4m) }
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var skills = await response.Content.ReadFromJsonAsync<JsonElement>();
        var skill = skills.EnumerateArray().Single();
        Assert.Equal(3, skill.GetProperty("skillId").GetInt32());
        Assert.Equal("ASP.NET Core", skill.GetProperty("name").GetString());
        Assert.Equal(level, skill.GetProperty("level").GetString());
        Assert.Equal(4m, skill.GetProperty("yearsOfExperience").GetDecimal());
    }

    [Fact]
    public async Task SetSkills_ReplacesUpdatesAndClearsWithoutAffectingBob()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);

        var aliceFirst = await aliceClient.PutAsJsonAsync(SkillsUpdateUrl, new
        {
            skills = new[] { Skill(1, "Beginner", 1m), Skill(2, "Intermediate", 2m) }
        });
        var bobSet = await bobClient.PutAsJsonAsync(SkillsUpdateUrl, new
        {
            skills = new[] { Skill(3, "Expert", 5m) }
        });
        var aliceReplace = await aliceClient.PutAsJsonAsync(SkillsUpdateUrl, new
        {
            skills = new[] { Skill(1, "Expert", 5m), Skill(3, "Advanced", 4m) }
        });
        var aliceProfile = await (await aliceClient.GetAsync(ProfileUrl)).Content.ReadFromJsonAsync<JsonElement>();
        var bobProfile = await (await bobClient.GetAsync(ProfileUrl)).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, aliceFirst.StatusCode);
        Assert.Equal(HttpStatusCode.OK, bobSet.StatusCode);
        Assert.Equal(HttpStatusCode.OK, aliceReplace.StatusCode);
        Assert.Equal(
            new[] { 1, 3 }.OrderBy(id => id),
            SkillIds(await aliceReplace.Content.ReadFromJsonAsync<JsonElement>()).OrderBy(id => id));
        var aliceSkills = aliceProfile.GetProperty("skills");
        Assert.Equal(new[] { 1, 3 }.OrderBy(id => id), SkillIds(aliceSkills).OrderBy(id => id));
        Assert.Equal(new[] { 3 }, SkillIds(bobProfile.GetProperty("skills")));
        Assert.Equal("Expert", aliceSkills.EnumerateArray()
            .Single(item => item.GetProperty("skillId").GetInt32() == 1)
            .GetProperty("level").GetString());

        var cleared = await aliceClient.PutAsJsonAsync(SkillsUpdateUrl, new { skills = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Empty(SkillIds(await cleared.Content.ReadFromJsonAsync<JsonElement>()));
    }

    [Fact]
    public async Task SetSkills_InvalidReplacementDoesNotMutatePersistedSkills()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        await client.PutAsJsonAsync(SkillsUpdateUrl, new { skills = new[] { Skill(1, "Expert", 5m) } });

        var invalid = await client.PutAsJsonAsync(SkillsUpdateUrl, new
        {
            skills = new[] { Skill(2, "Advanced", 3m), Skill(999999, "Expert", 1m) }
        });
        var profile = await (await client.GetAsync(ProfileUrl)).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(new[] { 1 }, SkillIds(profile.GetProperty("skills")));
        Assert.Equal("C#", profile.GetProperty("skills")[0].GetProperty("name").GetString());
    }

    [Theory]
    [InlineData("personal", 10)]
    [InlineData("skills", 30)]
    [InlineData("experience", 20)]
    [InlineData("portfolio", 20)]
    [InlineData("preferences", 10)]
    [InlineData("education", 10)]
    [InlineData("certification", 10)]
    public async Task ProfileCompletion_UsesSpecSectionWeights(string section, int expectedWeight)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        await client.PutAsJsonAsync(ProfileUrl, IncompleteProfileRequest());
        if (section == "preferences")
        {
            var preferences = IncompleteProfileRequest();
            preferences["preferredBudgetMin"] = 100m;
            preferences["preferredCurrency"] = "USD";
            await client.PutAsJsonAsync(ProfileUrl, preferences);
        }
        else
        {
            await AddCompletionSectionAsync(alice.Id, client, section);
        }

        var profile = await (await client.GetAsync(ProfileUrl)).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(expectedWeight, profile.GetProperty("profileCompletionPercentage").GetInt32());
        Assert.Equal(section == "personal", profile.GetProperty("completionSections")
            .GetProperty("personalInfo").GetBoolean());
        var completionFlag = section switch
        {
            "skills" => "skillsOrCv",
            "experience" => "experience",
            "portfolio" => "portfolio",
            "preferences" => "workPreferences",
            "education" or "certification" => "educationOrCertifications",
            _ => null
        };
        if (completionFlag is not null)
            Assert.True(profile.GetProperty("completionSections").GetProperty(completionFlag).GetBoolean());
    }

    [Fact]
    public async Task ProfileCompletion_AllPersistedSectionsTotal100AndSetCompleted()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        await client.PutAsJsonAsync(ProfileUrl, ProfileRequest());
        await AddCompletionSectionAsync(alice.Id, client, "skills");
        await AddCompletionSectionAsync(alice.Id, client, "experience");
        await AddCompletionSectionAsync(alice.Id, client, "portfolio");
        await AddCompletionSectionAsync(alice.Id, client, "preferences");
        await AddCompletionSectionAsync(alice.Id, client, "education");

        var profile = await (await client.GetAsync(ProfileUrl)).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(100, profile.GetProperty("profileCompletionPercentage").GetInt32());
        Assert.True(profile.GetProperty("isProfileCompleted").GetBoolean());
    }

    [Fact]
    public async Task ProfileCompletion_CvWithoutSkillsCountsForSkillsOrCvSection()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        await client.PutAsJsonAsync(ProfileUrl, IncompleteProfileRequest());
        await factory.WithDbAsync(db =>
        {
            db.CvFiles.Add(new CvFile
            {
                UserId = alice.Id,
                OriginalFileName = "synthetic.pdf",
                StoragePath = $"cv/{alice.Id}/synthetic.pdf",
                ContentType = "application/pdf",
                SizeBytes = 4
            });
            return db.SaveChangesAsync();
        });

        var profile = await (await client.GetAsync(ProfileUrl)).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(30, profile.GetProperty("profileCompletionPercentage").GetInt32());
        Assert.True(profile.GetProperty("completionSections").GetProperty("skillsOrCv").GetBoolean());
    }

    [Fact]
    public async Task ProfileAndSkillMutations_RequireJwt()
    {
        using var client = factory.CreateClient();

        var getProfile = await client.GetAsync(ProfileUrl);
        var upsertProfile = await client.PutAsJsonAsync(ProfileUrl, ProfileRequest());
        var setCategories = await client.PutAsJsonAsync(CategoriesUpdateUrl, new { categoryIds = new[] { 1 } });
        var setSkills = await client.PutAsJsonAsync(SkillsUpdateUrl, new { skills = new[] { Skill(1) } });

        Assert.Equal(HttpStatusCode.Unauthorized, getProfile.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, upsertProfile.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, setCategories.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, setSkills.StatusCode);
    }

    private async Task<object> InvalidSkillsRequestAsync(string scenario)
    {
        return scenario switch
        {
            "missing-list" => new { },
            "null-list" => new { skills = (object[]?)null },
            "null-item" => new { skills = new object?[] { null } },
            "duplicate-id" => new { skills = new[] { Skill(1), Skill(1, "Expert") } },
            "unknown-id" => new { skills = new[] { Skill(999999) } },
            "inactive-id" => new { skills = new[] { Skill(await InactiveSkillIdAsync()) } },
            "zero-id" => new { skills = new[] { Skill(0) } },
            "invalid-level-lowercase" => new { skills = new[] { Skill(1, "expert") } },
            "invalid-level-unknown" => new { skills = new[] { Skill(1, "Master") } },
            "negative-years" => new { skills = new[] { Skill(1, "Advanced", -1m) } },
            "years-over-60" => new { skills = new[] { Skill(1, "Advanced", 61m) } },
            "years-too-precise" => new { skills = new[] { Skill(1, "Advanced", 1.11m) } },
            "over-100-items" => new { skills = Enumerable.Range(1, 101).Select(_ => Skill(1)).ToArray() },
            _ => throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "Unknown invalid skills scenario.")
        };
    }

    private async Task<int> InactiveSkillIdAsync() =>
        await factory.WithDbAsync(async db =>
        {
            var inactive = await db.Skills.FirstOrDefaultAsync(skill => !skill.IsActive);
            if (inactive is not null)
                return inactive.Id;

            var skill = new Skill
            {
                Name = $"Inactive Regression {Guid.NewGuid():N}",
                NormalizedName = $"inactive-regression-{Guid.NewGuid():N}",
                IsActive = false
            };
            db.Skills.Add(skill);
            await db.SaveChangesAsync();
            return skill.Id;
        });

    private async Task AddCompletionSectionAsync(Guid userId, HttpClient client, string section)
    {
        switch (section)
        {
            case "personal":
                await client.PutAsJsonAsync(ProfileUrl, PersonalOnlyProfileRequest());
                break;
            case "skills":
                await client.PutAsJsonAsync(SkillsUpdateUrl, new { skills = new[] { Skill(3, "Advanced", 4m) } });
                break;
            case "experience":
                await factory.WithDbAsync(db =>
                {
                    db.Experiences.Add(new Experience
                    {
                        UserId = userId,
                        Title = "Synthetic completion experience",
                        StartDate = new DateOnly(2020, 1, 1)
                    });
                    return db.SaveChangesAsync();
                });
                break;
            case "portfolio":
                await factory.WithDbAsync(db =>
                {
                    db.Portfolios.Add(new Portfolio
                    {
                        UserId = userId,
                        ProjectName = "Synthetic completion project"
                    });
                    return db.SaveChangesAsync();
                });
                break;
            case "preferences":
                var preferences = ProfileRequest();
                preferences["preferredBudgetMin"] = 100m;
                preferences["preferredCurrency"] = "USD";
                await client.PutAsJsonAsync(ProfileUrl, preferences);
                break;
            case "education":
                await factory.WithDbAsync(db =>
                {
                    db.Educations.Add(new Education
                    {
                        UserId = userId,
                        Institution = "Regression University",
                        Degree = "BSc"
                    });
                    return db.SaveChangesAsync();
                });
                break;
            case "certification":
                await factory.WithDbAsync(db =>
                {
                    db.Certifications.Add(new Certification
                    {
                        UserId = userId,
                        CertificateName = "Regression Certificate"
                    });
                    return db.SaveChangesAsync();
                });
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(section), section, "Unknown completion section.");
        }
    }

    private static Dictionary<string, object?> ProfileRequest() => new()
    {
        ["fullName"] = "Alice Regression",
        ["headline"] = "Senior .NET Backend Developer",
        ["bio"] = "Builds synthetic API examples.",
        ["country"] = "Egypt",
        ["city"] = "Cairo",
        ["timeZone"] = "Africa/Cairo",
        ["phoneNumber"] = "+201000000000",
        ["additionalEmail"] = "alice.secondary@example.test",
        ["linkedInUrl"] = "https://example.test/linkedin",
        ["gitHubUrl"] = "https://example.test/github",
        ["portfolioWebsiteUrl"] = "https://example.test/portfolio",
        ["yearsOfExperience"] = 5m,
        ["experienceLevel"] = "Expert",
        ["availability"] = "FullTime",
        ["preferredWorkType"] = "Remote",
        ["preferredBudgetMin"] = 500m,
        ["preferredBudgetMax"] = 1500m,
        ["preferredCurrency"] = "USD",
        ["preferredBudgetType"] = "Fixed"
    };

    private static Dictionary<string, object?> IncompleteProfileRequest() => new()
    {
        ["fullName"] = "Alice Regression"
    };

    private static Dictionary<string, object?> PersonalOnlyProfileRequest() => new()
    {
        ["fullName"] = "Alice Regression",
        ["headline"] = "Senior .NET Backend Developer",
        ["bio"] = "Builds synthetic API examples.",
        ["country"] = "Egypt"
    };

    private static void ApplyInvalidProfileValue(Dictionary<string, object?> request, string scenario)
    {
        switch (scenario)
        {
            case "missing-name":
                request["fullName"] = null;
                break;
            case "long-name":
                request["fullName"] = new string('x', 101);
                break;
            case "long-headline":
                request["headline"] = new string('x', 151);
                break;
            case "long-bio":
                request["bio"] = new string('x', 2001);
                break;
            case "long-country":
                request["country"] = new string('x', 101);
                break;
            case "long-city":
                request["city"] = new string('x', 101);
                break;
            case "long-phone":
                request["phoneNumber"] = new string('x', 31);
                break;
            case "invalid-additional-email":
                request["additionalEmail"] = "not-an-email";
                break;
            case "invalid-linkedin-url":
                request["linkedInUrl"] = "ftp://example.test/profile";
                break;
            case "invalid-github-url":
                request["gitHubUrl"] = "not-a-url";
                break;
            case "invalid-portfolio-url":
                request["portfolioWebsiteUrl"] = "javascript:alert(1)";
                break;
            case "negative-years":
                request["yearsOfExperience"] = -1m;
                break;
            case "years-over-60":
                request["yearsOfExperience"] = 61m;
                break;
            case "years-too-precise":
                request["yearsOfExperience"] = 1.11m;
                break;
            case "invalid-experience-level":
                request["experienceLevel"] = "senior";
                break;
            case "invalid-availability":
                request["availability"] = "Sometimes";
                break;
            case "invalid-work-type":
                request["preferredWorkType"] = "Anywhere";
                break;
            case "invalid-budget-type":
                request["preferredBudgetType"] = "Anytime";
                break;
            case "negative-budget":
                request["preferredBudgetMin"] = -1m;
                break;
            case "budget-too-precise":
                request["preferredBudgetMin"] = 1.111m;
                break;
            case "budget-too-large":
                request["preferredBudgetMin"] = 10_000_000_000_000_000m;
                break;
            case "inverted-budget-range":
                request["preferredBudgetMin"] = 1500m;
                request["preferredBudgetMax"] = 500m;
                break;
            case "invalid-currency":
                request["preferredCurrency"] = "US1";
                break;
            case "budget-without-currency":
                request["preferredCurrency"] = null;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "Unknown invalid profile scenario.");
        }

    }

    private static object Skill(int skillId, string? level = "Advanced", decimal? years = 3m) =>
        new { skillId, level, yearsOfExperience = years };

    private static int[] CategoryIds(JsonElement categories) =>
        categories.EnumerateArray().Select(item => item.GetProperty("id").GetInt32()).ToArray();

    private static int[] SkillIds(JsonElement skills) =>
        skills.EnumerateArray().Select(item => item.GetProperty("skillId").GetInt32()).ToArray();
}
