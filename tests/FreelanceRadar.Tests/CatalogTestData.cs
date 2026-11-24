using FreelanceRadar.Data;
using FreelanceRadar.Models;
using Microsoft.Extensions.DependencyInjection;

namespace FreelanceRadar.Tests;

// Fresh, uniquely named catalog data per call, so tests do not depend on whatever seed data your database has.
//   CatA: Alpha, Zeta, Inactive(not active)      CatB: Alpha
public sealed record CatalogSeed(
    int CatA, int CatB, string CatASlug, string CatBSlug,
    int Alpha, int Zeta, int Inactive);

public static class CatalogTestData
{
    public static async Task<CatalogSeed> SeedCatalogAsync(this ApiFactory f)
    {
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var g = Guid.NewGuid().ToString("N")[..8];

        var catA = new Category { Name = $"CatA {g}", Slug = $"cat-a-{g}" };
        var catB = new Category { Name = $"CatB {g}", Slug = $"cat-b-{g}" };
        var alpha = new Skill { Name = $"Alpha {g}", NormalizedName = $"ALPHA {g}".ToUpperInvariant(), IsActive = true };
        var zeta = new Skill { Name = $"Zeta {g}", NormalizedName = $"ZETA {g}".ToUpperInvariant(), IsActive = true };
        var dead = new Skill { Name = $"Inactive {g}", NormalizedName = $"INACTIVE {g}".ToUpperInvariant(), IsActive = false };

        // Adjust SkillCategory / SkillCategories names if yours differ.
        alpha.SkillCategories.Add(new SkillCategory { Category = catA });
        alpha.SkillCategories.Add(new SkillCategory { Category = catB });
        zeta.SkillCategories.Add(new SkillCategory { Category = catA });
        dead.SkillCategories.Add(new SkillCategory { Category = catA });

        db.Skills.AddRange(alpha, zeta, dead);
        await db.SaveChangesAsync();

        return new CatalogSeed(catA.Id, catB.Id, catA.Slug, catB.Slug, alpha.Id, zeta.Id, dead.Id);
    }
}
