using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;

namespace FreelanceRadar.Endpoints;

public static class EducationEndpoints
{
    private const int MaxPerUser = 30;
    private const int MaxPageSize = 100;

    public static IEndpointRouteBuilder MapEducationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/profile/me/educations")
            .WithTags("Profile: Education")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/", GetAll).Produces<PagedResult<EducationResponse>>();
        group.MapPost("/", Create).Produces<EducationResponse>(StatusCodes.Status201Created).ProducesValidationProblem();
        group.MapPut("/{id:int}", Update).Produces<EducationResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/{id:int}", Remove).Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static FieldErrors Check(EducationRequest r, out string? institution, out string? degree,
        out string? fieldOfStudy, out string? description)
    {
        var v = new FieldErrors();
        institution = v.Text("institution", r.Institution, true, 200);
        degree = v.Text("degree", r.Degree, true, 150);
        fieldOfStudy = v.Text("fieldOfStudy", r.FieldOfStudy, false, 150);
        description = v.Text("description", r.Description, false, 2000);
        if (r.StartDate is not null && r.GraduationDate is not null && r.GraduationDate < r.StartDate)
            v.Add("graduationDate", "graduationDate must be on or after startDate.");
        return v;
    }

    private static EducationResponse ToResponse(Education e) =>
        new(e.Id, e.Institution, e.Degree, e.FieldOfStudy, e.StartDate, e.GraduationDate, e.Description,
            e.CreatedAt, e.UpdatedAt);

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

        var query = db.Educations.AsNoTracking()
            .Where(e => e.UserId == userId);
        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(e => e.GraduationDate)
            .ThenByDescending(e => e.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new EducationResponse(e.Id, e.Institution, e.Degree, e.FieldOfStudy, e.StartDate,
                e.GraduationDate, e.Description, e.CreatedAt, e.UpdatedAt))
            .ToListAsync();
        return Results.Ok(new PagedResult<EducationResponse>(items, page, pageSize, totalCount));
    }

    private static async Task<IResult> Create(EducationRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = Check(request, out var institution, out var degree, out var fieldOfStudy, out var description);
        if (v.HasErrors) return v.ToResult();

        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        if (await db.Educations.CountAsync(e => e.UserId == userId) >= MaxPerUser)
            return FieldErrors.Single("educations", $"At most {MaxPerUser} education items.");

        var entity = new Education
        {
            UserId = userId,
            Institution = institution!,
            Degree = degree!,
            FieldOfStudy = fieldOfStudy,
            StartDate = request.StartDate,
            GraduationDate = request.GraduationDate,
            Description = description
        };
        db.Educations.Add(entity);
        await db.SaveChangesAsync();

        return Results.Created($"/api/profile/me/educations/{entity.Id}", ToResponse(entity));
    }

    private static async Task<IResult> Update(int id, EducationRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = Check(request, out var institution, out var degree, out var fieldOfStudy, out var description);
        if (v.HasErrors) return v.ToResult();

        var entity = await db.Educations.FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);
        if (entity is null) return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Education item not found.");

        entity.Institution = institution!;
        entity.Degree = degree!;
        entity.FieldOfStudy = fieldOfStudy;
        entity.StartDate = request.StartDate;
        entity.GraduationDate = request.GraduationDate;
        entity.Description = description;
        await db.SaveChangesAsync();

        return Results.Ok(ToResponse(entity));
    }

    private static async Task<IResult> Remove(int id, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var entity = await db.Educations.FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);
        if (entity is null) return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Education item not found.");

        db.Educations.Remove(entity);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
}
