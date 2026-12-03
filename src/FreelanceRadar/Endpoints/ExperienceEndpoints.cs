using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;

namespace FreelanceRadar.Endpoints;

public static class ExperienceEndpoints
{
    private const int MaxPerUser = 50;
    private const int MaxPageSize = 100;

    public static IEndpointRouteBuilder MapExperienceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/profile/me/experiences")
            .WithTags("Profile: Experiences")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/", GetAll).Produces<PagedResult<ExperienceResponse>>().ProducesValidationProblem();
        group.MapPost("/", Create).Produces<ExperienceResponse>(StatusCodes.Status201Created).ProducesValidationProblem();
        group.MapPut("/{id:int}", Update).Produces<ExperienceResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/{id:int}", Remove).Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static FieldErrors Check(ExperienceRequest r, out string? jobTitle, out string? companyOrClient,
        out DateOnly start, out DateOnly? end, out string? description)
    {
        var v = new FieldErrors();
        jobTitle = v.Text("jobTitle", r.JobTitle, true, 150);
        companyOrClient = v.Text("companyOrClient", r.CompanyOrClient, false, 150);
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

        var query = db.Experiences.AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.StartDate)
            .ThenByDescending(e => e.Id);
        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new ExperienceResponse(e.Id, e.Title, e.Company, e.StartDate, e.EndDate, e.Description))
            .ToListAsync();
        return Results.Ok(new PagedResult<ExperienceResponse>(items, page, pageSize, totalCount));
    }

    private static async Task<IResult> Create(ExperienceRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = Check(request, out var jobTitle, out var companyOrClient, out var start, out var end, out var description);
        if (v.HasErrors) return v.ToResult();

        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        if (await db.Experiences.CountAsync(e => e.UserId == userId) >= MaxPerUser)
            return FieldErrors.Single("experiences", $"At most {MaxPerUser} experiences.");

        var entity = new Experience
        {
            UserId = userId,
            Title = jobTitle!,
            Company = companyOrClient,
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

        var v = Check(request, out var jobTitle, out var companyOrClient, out var start, out var end, out var description);
        if (v.HasErrors) return v.ToResult();

        var entity = await db.Experiences.FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);
        if (entity is null) return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Experience not found.");

        entity.Title = jobTitle!;
        entity.Company = companyOrClient;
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
