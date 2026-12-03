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
    private const int MaxPageSize = 100;

    public static IEndpointRouteBuilder MapPortfolioEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/profile/me/portfolios")
            .WithTags("Profile: Portfolios")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/", GetAll).Produces<PortfolioPageResponse>();
        group.MapPost("/", Create).Produces<PortfolioResponse>(StatusCodes.Status201Created).ProducesValidationProblem();
        group.MapPut("/{id:int}", Update).Produces<PortfolioResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/{id:int}", Remove).Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static FieldErrors Check(PortfolioRequest r, out string? title, out string? description,
        out string? role, out string? technologies, out string? projectUrl, out string? imageUrl)
    {
        var v = new FieldErrors();
        title = v.Text("projectName", r.ProjectName, true, 150);
        description = v.Text("description", r.Description, false, 2000);
        role = v.Text("role", r.Role, false, 100);
        technologies = v.Text("technologies", r.Technologies, false, 500);
        projectUrl = v.Url("projectUrl", r.ProjectUrl);
        imageUrl = v.Url("imageUrl", r.ImageUrl);
        return v;
    }

    private static PortfolioResponse ToResponse(Portfolio p) =>
        new(p.Id, p.ProjectName, p.Description, p.Role, p.Technologies, p.ProjectUrl, p.ImageUrl, p.CompletedAt,
            p.CreatedAt, p.UpdatedAt);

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

        var query = db.Portfolios.AsNoTracking()
            .Where(p => p.UserId == userId);
        var totalCount = await query.CountAsync();
        var rows = await query
            .OrderByDescending(p => p.CompletedAt)
            .ThenByDescending(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PortfolioResponse(p.Id, p.ProjectName, p.Description, p.Role, p.Technologies,
                p.ProjectUrl, p.ImageUrl, p.CompletedAt, p.CreatedAt, p.UpdatedAt))
            .ToListAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        return Results.Ok(new PortfolioPageResponse(
            rows, page, pageSize, totalCount, totalPages,
            page < totalPages, page > 1 && totalCount > 0));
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
            ProjectName = title!,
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

        entity.ProjectName = title!;
        entity.Description = description;
        entity.Role = role;
        entity.Technologies = technologies;
        entity.ProjectUrl = projectUrl;
        entity.ImageUrl = imageUrl;
        entity.CompletedAt = request.CompletedAt;
        entity.UpdatedAt = DateTime.UtcNow;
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
