using System.Net.Http.Json;

namespace FreelanceRadar.Tests;

public static class PortfolioTestData
{
    public const string Url = "/api/profile/me/portfolios";

    public static Dictionary<string, object?> Body(params (string Key, object? Value)[] overrides)
    {
        var d = new Dictionary<string, object?>
        {
            ["projectName"] = "E-Commerce API",
            ["description"] = "Online store backend.",
            ["projectUrl"] = "https://example.com/project",
            ["imageUrl"] = "https://example.com/image.png",
            ["completedAt"] = "2024-06-15"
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
