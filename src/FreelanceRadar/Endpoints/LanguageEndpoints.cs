using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;

namespace FreelanceRadar.Endpoints;

public static class LanguageEndpoints
{
    private const int MaxPerUser = 20;
    private const int MaxPageSize = 100;

    public static IEndpointRouteBuilder MapLanguageEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/profile/me/languages")
            .WithTags("Profile: Languages")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/", GetAll).Produces<PagedResult<LanguageResponse>>();
        group.MapPost("/", Create).Produces<LanguageResponse>(StatusCodes.Status201Created).ProducesValidationProblem();
        group.MapPut("/{id:int}", Update).Produces<LanguageResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/{id:int}", Remove).Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static FieldErrors Check(LanguageRequest r, out string? language, out LanguageProficiency? level)
    {
        var v = new FieldErrors();
        language = v.Text("language", r.Language, true, 50);
        if (string.IsNullOrWhiteSpace(r.ProficiencyLevel))
        {
            v.Add("proficiencyLevel", "proficiencyLevel is required.");
            level = null;
        }
        else
        {
            level = v.EnumValue<LanguageProficiency>("proficiencyLevel", r.ProficiencyLevel);
        }
        return v;
    }

    private static LanguageResponse ToResponse(UserLanguage l) =>
        new(l.Id, l.Language, l.ProficiencyLevel.ToString());

    private static async Task<IResult> GetAll(
        ClaimsPrincipal principal,
        AppDbContext db,
        int page = 1,
        int pageSize = 20)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = new FieldErrors();
        if (page < 1) v.Add("page", "page must be at least 1.");
        if (pageSize is < 1 or > MaxPageSize) v.Add("pageSize", $"pageSize must be between 1 and {MaxPageSize}.");
        if (pageSize > 0 && page > int.MaxValue / pageSize)
            v.Add("page", "page is too large.");
        if (v.HasErrors) return v.ToResult();

        var query = db.UserLanguages.AsNoTracking()
            .Where(l => l.UserId == userId);
        var totalCount = await query.CountAsync();
        var rows = await query
            .OrderBy(l => l.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return Results.Ok(new PagedResult<LanguageResponse>(
            rows.Select(ToResponse).ToList(), page, pageSize, totalCount));
    }

    private static async Task<IResult> Create(LanguageRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = Check(request, out var language, out var level);
        if (v.HasErrors) return v.ToResult();

        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();

        var existing = await db.UserLanguages.Where(l => l.UserId == userId).Select(l => l.Language).ToListAsync();
        if (existing.Count >= MaxPerUser)
            return FieldErrors.Single("languages", $"At most {MaxPerUser} languages.");
        if (existing.Any(x => string.Equals(x, language, StringComparison.OrdinalIgnoreCase)))
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Language already added.");

        var entity = new UserLanguage
        {
            UserId = userId,
            Language = language!,
            ProficiencyLevel = level!.Value
        };
        db.UserLanguages.Add(entity);
        await db.SaveChangesAsync();

        return Results.Created($"/api/profile/me/languages/{entity.Id}", ToResponse(entity));
    }

    private static async Task<IResult> Update(int id, LanguageRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = Check(request, out var language, out var level);
        if (v.HasErrors) return v.ToResult();

        var entity = await db.UserLanguages.FirstOrDefaultAsync(l => l.Id == id && l.UserId == userId);
        if (entity is null) return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Language not found.");

        var others = await db.UserLanguages.Where(l => l.UserId == userId && l.Id != id).Select(l => l.Language).ToListAsync();
        if (others.Any(x => string.Equals(x, language, StringComparison.OrdinalIgnoreCase)))
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Language already added.");

        entity.Language = language!;
        entity.ProficiencyLevel = level!.Value;
        await db.SaveChangesAsync();

        return Results.Ok(ToResponse(entity));
    }

    private static async Task<IResult> Remove(int id, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var entity = await db.UserLanguages.FirstOrDefaultAsync(l => l.Id == id && l.UserId == userId);
        if (entity is null) return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Language not found.");

        db.UserLanguages.Remove(entity);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
}
