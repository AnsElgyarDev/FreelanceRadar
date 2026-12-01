using System.Security.Claims;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Services.Ai;
using Microsoft.AspNetCore.Mvc;

namespace FreelanceRadar.Endpoints;

public static class ProposalEndpoints
{
    public static IEndpointRouteBuilder MapProposalEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/proposals")
            .WithTags("Proposals")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapPost("/generate", Generate);
        group.MapGet("/{proposalId:int}", Get);
        group.MapGet("/{proposalId:int}/versions", GetVersions);
        group.MapPut("/{proposalId:int}", Update);
        group.MapPost("/{proposalId:int}/regenerate", Regenerate);
        group.MapPost("/{proposalId:int}/save", Save);

        return app;
    }

    private static async Task<IResult> Generate(
        ProposalGenerateRequest request,
        ClaimsPrincipal principal,
        AppDbContext db,
        IProposalService proposals,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();

        var v = new FieldErrors();
        if (request.OpportunityId is null && request.GenerationId is null)
            v.Add("opportunityId", "opportunityId is required for a new generation.");
        if (request.OpportunityId is <= 0) v.Add("opportunityId", "opportunityId must be positive.");
        if (request.GenerationId is <= 0) v.Add("generationId", "generationId must be positive.");
        var instructions = v.Text("additionalInstructions", request.AdditionalInstructions, false, 2000);
        if (v.HasErrors) return v.ToResult();

        try
        {
            var result = await proposals.GenerateAsync(userId,
                request with { AdditionalInstructions = instructions }, cancellationToken);
            if (result is null)
                return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Generation or opportunity not found.");
            return Results.Ok(result);
        }
        catch (ProposalProviderException ex)
        {
            return ProviderProblem(ex.Failure);
        }
    }

    private static async Task<IResult> Get(
        int proposalId,
        ClaimsPrincipal principal,
        AppDbContext db,
        IProposalService proposals,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        var result = await proposals.GetAsync(userId, proposalId, cancellationToken);
        return result is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Proposal not found.")
            : Results.Ok(result);
    }

    private static async Task<IResult> GetVersions(
        int proposalId,
        ClaimsPrincipal principal,
        AppDbContext db,
        IProposalService proposals,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        var result = await proposals.GetVersionsAsync(userId, proposalId, cancellationToken);
        if (result.Count == 0)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Proposal not found.");
        return Results.Ok(result);
    }

    private static async Task<IResult> Update(
        int proposalId,
        UpdateProposalRequest request,
        ClaimsPrincipal principal,
        AppDbContext db,
        IProposalService proposals,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        var v = new FieldErrors();
        var content = v.Text("content", request.Content, true, 10000);
        if (v.HasErrors) return v.ToResult();

        var result = await proposals.UpdateAsync(userId, proposalId,
            request with { Content = content }, cancellationToken);
        return result is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Proposal not found.")
            : Results.Ok(result);
    }

    private static async Task<IResult> Regenerate(
        int proposalId,
        RegenerateProposalRequest request,
        ClaimsPrincipal principal,
        AppDbContext db,
        IProposalService proposals,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        var v = new FieldErrors();
        var instructions = v.Text("additionalInstructions", request.AdditionalInstructions, false, 2000);
        if (v.HasErrors) return v.ToResult();

        try
        {
            var result = await proposals.RegenerateAsync(userId, proposalId,
                request with { AdditionalInstructions = instructions }, cancellationToken);
            return result is null
                ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Proposal not found.")
                : Results.Ok(result);
        }
        catch (ProposalProviderException ex)
        {
            return ProviderProblem(ex.Failure);
        }
    }

    private static async Task<IResult> Save(
        int proposalId,
        ClaimsPrincipal principal,
        AppDbContext db,
        IProposalService proposals,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        var result = await proposals.SaveAsync(userId, proposalId, cancellationToken);
        return result is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Proposal not found.")
            : Results.Ok(result);
    }

    private static IResult ProviderProblem(AiProviderFailure failure)
    {
        var status = failure switch
        {
            AiProviderFailure.ProviderTimeout => StatusCodes.Status504GatewayTimeout,
            AiProviderFailure.RateLimited or AiProviderFailure.TokenOrUsageLimit => StatusCodes.Status429TooManyRequests,
            AiProviderFailure.NotConfigured or AiProviderFailure.ProviderUnavailable => StatusCodes.Status503ServiceUnavailable,
            AiProviderFailure.InvalidResponse or AiProviderFailure.ProviderRejectedRequest => StatusCodes.Status502BadGateway,
            _ => StatusCodes.Status502BadGateway
        };
        var problem = new ProblemDetails
        {
            Status = status,
            Title = "AI provider request failed.",
            Detail = failure.ToString(),
            Extensions = { ["providerStatus"] = failure.ToString() }
        };
        return Results.Json(problem, statusCode: status, contentType: "application/problem+json");
    }
}
