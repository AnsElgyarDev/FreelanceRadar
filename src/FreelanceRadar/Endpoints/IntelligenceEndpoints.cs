using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Helpers;
using FreelanceRadar.Services.Ai;

namespace FreelanceRadar.Endpoints;

public static class IntelligenceEndpoints
{
    public static IEndpointRouteBuilder MapIntelligenceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/intelligence/opportunities")
            .WithTags("Opportunity and Client Intelligence")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/{opportunityId:int}/score", GetScore);
        group.MapGet("/{opportunityId:int}/factors", GetFactors);
        group.MapGet("/{opportunityId:int}/client", GetClient);

        return app;
    }

    private static async Task<IResult> GetScore(
        int opportunityId,
        ClaimsPrincipal principal,
        AppDbContext db,
        IOpportunityIntelligenceService intelligence,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        if (opportunityId <= 0)
            return FieldErrors.Single("opportunityId", "opportunityId must be positive.");

        var result = await intelligence.GetForUserAsync(userId, opportunityId, cancellationToken);
        return result is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Opportunity not found.")
            : Results.Ok(result);
    }

    private static async Task<IResult> GetFactors(
        int opportunityId,
        ClaimsPrincipal principal,
        AppDbContext db,
        IOpportunityIntelligenceService intelligence,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        if (opportunityId <= 0)
            return FieldErrors.Single("opportunityId", "opportunityId must be positive.");

        var result = await intelligence.GetForUserAsync(userId, opportunityId, cancellationToken);
        if (result is null)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Opportunity not found.");

        return Results.Ok(new Dtos.OpportunityFactorBreakdownResponse(
            result.OpportunityId,
            result.CoveragePercentage,
            result.IsComplete,
            result.Factors,
            result.MissingFactors));
    }

    private static async Task<IResult> GetClient(
        int opportunityId,
        ClaimsPrincipal principal,
        AppDbContext db,
        IOpportunityIntelligenceService intelligence,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        if (opportunityId <= 0)
            return FieldErrors.Single("opportunityId", "opportunityId must be positive.");

        var result = await intelligence.GetForUserAsync(userId, opportunityId, cancellationToken);
        if (result is null)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Opportunity not found.");

        var opportunity = await db.Opportunities.AsNoTracking()
            .Include(o => o.Client)
            .FirstOrDefaultAsync(o => o.Id == opportunityId && o.IsActive, cancellationToken);
        var client = opportunity?.Client;

        var reliability = result.Factors.First(f => f.Name == "ClientReliability");
        var hiring = result.Factors.First(f => f.Name == "ClientHiringRate");
        var summary = client is null
            ? "Client intelligence is unavailable because no client record is associated with this opportunity."
            : $"Client evidence is {reliability.Reason} Hiring evidence: {hiring.Reason}";

        return Results.Ok(new Dtos.ClientIntelligenceResponse(
            opportunityId,
            client?.Id,
            client?.DisplayName,
            client?.Rating,
            client?.TotalProjectsPosted,
            client?.TotalProjectsHired,
            client?.HiringRate,
            client?.PaymentVerified,
            client?.TotalReviews,
            new List<Dtos.OpportunityIntelligenceFactor> { reliability, hiring },
            summary));
    }
}
