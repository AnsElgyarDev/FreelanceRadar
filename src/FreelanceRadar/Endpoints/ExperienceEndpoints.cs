using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;

namespace FreelanceRadar.Endpoints;

// Work history of the current user. Ownership rule: every query filters by the token's user id,
// so asking for somebody else's record behaves exactly like asking for one that does not exist (404).
public static class ExperienceEndpoints
{
    private const int MaxPerUser = 50;

    public static IEndpointRouteBuilder MapExperienceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/profile/me/experiences")
            .WithTags("Profile: Experiences")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/", GetAll).Produces<List<ExperienceResponse>>();
        group.MapPost("/", Create).Produces<ExperienceResponse>(StatusCodes.Status201Created).ProducesValidationProblem();
        group.MapPut("/{id:int}", Update).Produces<ExperienceResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/{id:int}", Remove).Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static FieldErrors Check(ExperienceRequest r, out string? title, out string? company,
        out DateOnly start, out DateOnly? end, out string? description)
    {
        var v = new FieldErrors();
        title = v.Text("title", r.Title, true, 150);
        company = v.Text("company", r.Company, false, 150);
        description = v.Text("description", r.Description, false, 2000);

        if (r.StartDate is null) v.Add("startDate", "startDate is required (yyyy-MM-dd).");
        start = r.StartDate ?? default;
        end = r.EndDate;
        if (r.StartDate is not null && end is not null && end < r.StartDate)
            v.Add("endDate", "endDate must be on or after startDate (or null if this is the current job).");

        return v;
    }

    private static ExperienceResponse ToResponse(Experience e) =>
        new(e.Id, e.Title, e.Company, e.StartDate, e.EndDate, e.Description);

    private static async Task<IResult> GetAll(ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var items = await db.Experiences.AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.StartDate)
            .Select(e => new ExperienceResponse(e.Id, e.Title, e.Company, e.StartDate, e.EndDate, e.Description))
            .ToListAsync();
        return Results.Ok(items);
    }

    private static async Task<IResult> Create(ExperienceRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = Check(request, out var title, out var company, out var start, out var end, out var description);
        if (v.HasErrors) return v.ToResult();

        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        if (await db.Experiences.CountAsync(e => e.UserId == userId) >= MaxPerUser)
            return FieldErrors.Single("experiences", $"At most {MaxPerUser} experiences.");

        var entity = new Experience
        {
            UserId = userId,
            Title = title!,
            Company = company,
            StartDate = start,
            EndDate = end,
            Description = description
        };
        db.Experiences.Add(entity);
        await db.SaveChangesAsync();

        return Results.Created($"/api/profile/me/experiences/{entity.Id}", ToResponse(entity));
    }

    private static async Task<IResult> Update(int id, ExperienceRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = Check(request, out var title, out var company, out var start, out var end, out var description);
        if (v.HasErrors) return v.ToResult();

        var entity = await db.Experiences.FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);
        if (entity is null) return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Experience not found.");

        entity.Title = title!;
        entity.Company = company;
        entity.StartDate = start;
        entity.EndDate = end;
        entity.Description = description;
        await db.SaveChangesAsync();

        return Results.Ok(ToResponse(entity));
    }

    private static async Task<IResult> Remove(int id, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var entity = await db.Experiences.FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);
        if (entity is null) return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Experience not found.");

        db.Experiences.Remove(entity);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
}
