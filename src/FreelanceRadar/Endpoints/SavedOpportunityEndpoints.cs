using System.Security.Claims;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;

namespace FreelanceRadar.Endpoints;

public static class SavedOpportunityEndpoints
{
    public static IEndpointRouteBuilder MapSavedOpportunityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/saved-opportunities")
            .WithTags("Saved Opportunities")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/", GetAll);
        group.MapPost("/", Add);
        group.MapGet("/{opportunityId:int}/status", GetStatus);
        group.MapDelete("/{opportunityId:int}", Remove);

        return app;
    }

    private static OpportunitySummary ToSummary(Opportunity o) => new(
        o.Id,
        o.ExternalOpportunityId,
        o.PlatformId,
        o.Platform?.DisplayName,
        o.Platform?.Slug,
        o.Title,
        o.ProjectUrl,
        o.BudgetType.ToString(),
        o.BudgetMin,
        o.BudgetMax,
        o.Currency,
        o.ExperienceLevel?.ToString(),
        o.CategoryId,
        o.Category?.Name,
        o.ClientId,
        o.Client?.DisplayName,
        o.PublishedAt,
        o.CollectedAt,
        o.LastUpdatedAt,
        o.SourceType.ToString(),
        o.DataStatus.ToString(),
        o.IsActive);

    private static async Task<IResult> GetAll(
        ClaimsPrincipal principal,
        AppDbContext db,
        int page = 1,
        int pageSize = 20)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = new FieldErrors();
        if (page < 1) v.Add("page", "page must be at least 1.");
        if (pageSize is < 1 or > 100) v.Add("pageSize", "pageSize must be between 1 and 100.");
        if (pageSize > 0 && page > int.MaxValue / pageSize)
            v.Add("page", "page is too large.");
        if (v.HasErrors) return v.ToResult();

        var query = db.SavedOpportunities.AsNoTracking()
            .Where(s => s.UserId == userId);
        var totalCount = await query.CountAsync();
        var rows = await query
            .Include(s => s.Opportunity).ThenInclude(o => o.Platform)
            .Include(s => s.Opportunity).ThenInclude(o => o.Category)
            .Include(s => s.Opportunity).ThenInclude(o => o.Client)
            .OrderByDescending(s => s.SavedAt)
            .ThenByDescending(s => s.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = rows
            .Select(s => new SavedOpportunityResponse(s.Id, s.SavedAt, ToSummary(s.Opportunity)))
            .ToList();

        return Results.Ok(new PagedResult<SavedOpportunityResponse>(items, page, pageSize, totalCount));
    }

    private static async Task<IResult> Add(
        SaveOpportunityRequest request,
        ClaimsPrincipal principal,
        AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (request.OpportunityId <= 0)
            return FieldErrors.Single("opportunityId", "opportunityId must be a positive integer.");
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();

        var opportunity = await db.Opportunities.AsNoTracking()
            .Where(o => o.Id == request.OpportunityId && o.IsActive)
            .Select(o => new { o.Id, o.Title })
            .FirstOrDefaultAsync();
        if (opportunity is null)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Opportunity not found.");

        if (await db.SavedOpportunities.AnyAsync(s =>
                s.UserId == userId && s.OpportunityId == request.OpportunityId))
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Opportunity already saved.");
        }

        var saved = new SavedOpportunity
        {
            UserId = userId,
            OpportunityId = request.OpportunityId
        };
        db.SavedOpportunities.Add(saved);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Opportunity already saved.");
        }

        return Results.Created(
            $"/api/saved-opportunities/{saved.OpportunityId}/status",
            new SavedOpportunityStatusResponse(saved.OpportunityId, true, saved.SavedAt, true));
    }

    private static async Task<IResult> GetStatus(
        int opportunityId,
        ClaimsPrincipal principal,
        AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (opportunityId <= 0)
            return FieldErrors.Single("opportunityId", "opportunityId must be a positive integer.");

        var isActive = await db.Opportunities.AsNoTracking()
            .Where(o => o.Id == opportunityId)
            .Select(o => (bool?)o.IsActive)
            .FirstOrDefaultAsync();
        if (isActive is null)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Opportunity not found.");

        var savedAt = await db.SavedOpportunities.AsNoTracking()
            .Where(s => s.UserId == userId && s.OpportunityId == opportunityId)
            .Select(s => (DateTime?)s.SavedAt)
            .FirstOrDefaultAsync();

        return Results.Ok(new SavedOpportunityStatusResponse(opportunityId, savedAt.HasValue, savedAt, isActive.Value));
    }

    private static async Task<IResult> Remove(
        int opportunityId,
        ClaimsPrincipal principal,
        AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (opportunityId <= 0)
            return FieldErrors.Single("opportunityId", "opportunityId must be a positive integer.");

        var saved = await db.SavedOpportunities.FirstOrDefaultAsync(s =>
            s.UserId == userId && s.OpportunityId == opportunityId);
        if (saved is null)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Saved opportunity not found.");

        db.SavedOpportunities.Remove(saved);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
}
