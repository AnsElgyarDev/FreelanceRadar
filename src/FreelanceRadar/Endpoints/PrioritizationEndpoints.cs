using System.Security.Claims;
using FreelanceRadar.Data;
using FreelanceRadar.Helpers;
using FreelanceRadar.Services.Ai;

namespace FreelanceRadar.Endpoints;

public static class PrioritizationEndpoints
{
    public static IEndpointRouteBuilder MapPrioritizationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/opportunities")
            .WithTags("Prioritization")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/prioritized", GetRanked);
        group.MapGet("/{opportunityId:int}/priority", GetPriority);

        return app;
    }

    private static async Task<IResult> GetRanked(
        ClaimsPrincipal principal,
        AppDbContext db,
        IPrioritizationService prioritization,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();

        var v = new FieldErrors();
        if (page < 1) v.Add("page", "page must be at least 1.");
        if (pageSize is < 1 or > 100) v.Add("pageSize", "pageSize must be between 1 and 100.");
        if (pageSize >= 1 && page > int.MaxValue / pageSize) v.Add("page", "page is too large.");
        if (v.HasErrors) return v.ToResult();

        var result = await prioritization.GetRankedAsync(userId, page, pageSize, cancellationToken);
        return Results.Ok(result);
    }

    private static async Task<IResult> GetPriority(
        int opportunityId,
        ClaimsPrincipal principal,
        AppDbContext db,
        IPrioritizationService prioritization,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        if (opportunityId <= 0)
            return FieldErrors.Single("opportunityId", "opportunityId must be positive.");

        var result = await prioritization.GetPriorityAsync(userId, opportunityId, cancellationToken);
        return result is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Opportunity not found.")
            : Results.Ok(result);
    }
}
