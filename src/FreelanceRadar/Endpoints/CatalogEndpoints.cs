using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;

namespace FreelanceRadar.Endpoints;

// Read-only reference data the mobile app needs to build its forms (pick skills and categories).
// Public on purpose: it is static, non-sensitive data. To require login, replace AllowAnonymous with RequireAuthorization.
public static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/categories", GetCategories)
            .WithTags("Catalog").AllowAnonymous()
            .Produces<List<CategoryResponse>>();

        // Flat list; each skill carries its categories. Optional filter: ?categoryId=1
        app.MapGet("/skills", GetSkills)
            .WithTags("Catalog").AllowAnonymous()
            .Produces<List<SkillResponse>>();

        // Grouped by category. A skill that belongs to several categories appears under each of them,
        // so de-duplicate by skill id when a single flat list is needed.
        app.MapGet("/skills/catalog", GetCatalog)
            .WithTags("Catalog").AllowAnonymous()
            .Produces<List<CatalogGroup>>();

        return app;
    }

    private static async Task<IResult> GetCategories(AppDbContext db)
    {
        var categories = await db.Categories.AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => new CategoryResponse(c.Id, c.Name, c.Slug))
            .ToListAsync();

        return Results.Ok(categories);
    }

    private static async Task<IResult> GetSkills(AppDbContext db, int? categoryId)
    {
        var query = db.Skills.AsNoTracking().Where(s => s.IsActive);
        if (categoryId is not null)
            query = query.Where(s => s.SkillCategories.Any(sc => sc.CategoryId == categoryId));

        var skills = await query
            .OrderBy(s => s.Name)
            .Select(s => new SkillResponse(
                s.Id,
                s.Name,
                s.SkillCategories
                    .OrderBy(sc => sc.CategoryId)
                    .Select(sc => new CategoryResponse(sc.Category.Id, sc.Category.Name, sc.Category.Slug))
                    .ToList()))
            .ToListAsync();
            
        return Results.Ok(skills);
    }

    private static async Task<IResult> GetCatalog(AppDbContext db)
    {
        var groups = await db.Categories.AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => new CatalogGroup(
                new CategoryResponse(c.Id, c.Name, c.Slug),
                c.SkillCategories
                    .Where(sc => sc.Skill.IsActive)
                    .OrderBy(sc => sc.Skill.Name)
                    .Select(sc => new SkillSummary(sc.Skill.Id, sc.Skill.Name))
                    .ToList()))
            .ToListAsync();
        return Results.Ok(groups);
    }
}
