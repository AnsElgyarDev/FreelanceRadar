using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;

namespace FreelanceRadar.Endpoints;

public static class PortfolioEndpoints
{
    private const int MaxPerUser = 50;

    public static IEndpointRouteBuilder MapPortfolioEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/profile/me/portfolios")
            .WithTags("Profile: Portfolios")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/", GetAll).Produces<List<PortfolioResponse>>();
        group.MapPost("/", Create).Produces<PortfolioResponse>(StatusCodes.Status201Created).ProducesValidationProblem();
        group.MapPut("/{id:int}", Update).Produces<PortfolioResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/{id:int}", Remove).Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static FieldErrors Check(PortfolioRequest r, out string? title, out string? description,
        out string? role, out string? technologies, out string? projectUrl, out string? imageUrl)
    {
        var v = new FieldErrors();
        title = v.Text("title", r.Title, true, 150);
        description = v.Text("description", r.Description, false, 2000);
        role = v.Text("role", r.Role, false, 100);
        technologies = v.Text("technologies", r.Technologies, false, 500);
        projectUrl = v.Url("projectUrl", r.ProjectUrl);
        imageUrl = v.Url("imageUrl", r.ImageUrl);
        return v;
    }

    private static PortfolioResponse ToResponse(Portfolio p) =>
        new(p.Id, p.Title, p.Description, p.Role, p.Technologies, p.ProjectUrl, p.ImageUrl, p.CompletedAt);

    private static async Task<IResult> GetAll(ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var items = await db.Portfolios.AsNoTracking()
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CompletedAt)
            .ThenByDescending(p => p.Id)
            .Select(p => new PortfolioResponse(p.Id, p.Title, p.Description, p.Role, p.Technologies, p.ProjectUrl, p.ImageUrl, p.CompletedAt))
            .ToListAsync();
        return Results.Ok(items);
    }

    private static async Task<IResult> Create(PortfolioRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = Check(request, out var title, out var description, out var role, out var technologies, out var projectUrl, out var imageUrl);
        if (v.HasErrors) return v.ToResult();

        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        if (await db.Portfolios.CountAsync(p => p.UserId == userId) >= MaxPerUser)
            return FieldErrors.Single("portfolios", $"At most {MaxPerUser} portfolio items.");

        var entity = new Portfolio
        {
            UserId = userId,
            Title = title!,
            Description = description,
            Role = role,
            Technologies = technologies,
            ProjectUrl = projectUrl,
            ImageUrl = imageUrl,
            CompletedAt = request.CompletedAt
        };
        db.Portfolios.Add(entity);
        await db.SaveChangesAsync();

        return Results.Created($"/api/profile/me/portfolios/{entity.Id}", ToResponse(entity));
    }

    private static async Task<IResult> Update(int id, PortfolioRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = Check(request, out var title, out var description, out var role, out var technologies, out var projectUrl, out var imageUrl);
        if (v.HasErrors) return v.ToResult();

        var entity = await db.Portfolios.FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);
        if (entity is null) return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Portfolio item not found.");

        entity.Title = title!;
        entity.Description = description;
        entity.Role = role;
        entity.Technologies = technologies;
        entity.ProjectUrl = projectUrl;
        entity.ImageUrl = imageUrl;
        entity.CompletedAt = request.CompletedAt;
        await db.SaveChangesAsync();

        return Results.Ok(ToResponse(entity));
    }

    private static async Task<IResult> Remove(int id, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var entity = await db.Portfolios.FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);
        if (entity is null) return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Portfolio item not found.");

        db.Portfolios.Remove(entity);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
}
