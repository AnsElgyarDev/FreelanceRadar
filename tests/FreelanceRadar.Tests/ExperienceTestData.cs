using System.Net.Http.Json;

namespace FreelanceRadar.Tests;

public static class ExperienceTestData
{
    public const string Url = "/api/profile/me/experiences";

    public static Dictionary<string, object?> Body(params (string Key, object? Value)[] overrides)
    {
        var d = new Dictionary<string, object?>
        {
            ["jobTitle"] = "Backend Developer",
            ["companyOrClient"] = "Tech Solutions",
            ["startDate"] = "2022-01-01",
            ["endDate"] = null,
            ["description"] = "Built APIs."
        };
        foreach (var (k, v) in overrides) d[k] = v;
        return d;
    }

    public static async Task<int> CreateAsync(HttpClient c, params (string Key, object? Value)[] overrides)
    {
        var res = await c.PostAsJsonAsync(Url, Body(overrides));
        res.EnsureSuccessStatusCode();
        return (await res.Json()).GetProperty("id").GetInt32();
    }
}
