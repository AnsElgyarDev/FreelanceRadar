using System.Security.Claims;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Services.Ai;
using Microsoft.AspNetCore.Mvc;

namespace FreelanceRadar.Endpoints;

public static class AssistantEndpoints
{
    public static IEndpointRouteBuilder MapAssistantEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/assistant/conversations")
            .WithTags("AI Assistant")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapPost("/", CreateConversation);
        group.MapGet("/", GetConversations);
        group.MapGet("/{conversationId:int}/messages", GetMessages);
        group.MapPost("/{conversationId:int}/messages", SendMessage);
        group.MapDelete("/{conversationId:int}", DeleteConversation);

        return app;
    }

    private static async Task<IResult> CreateConversation(CreateAssistantConversationRequest request, ClaimsPrincipal principal, AppDbContext db, IAssistantService assistant, CancellationToken cancellationToken)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        var v = new FieldErrors();
        var title = v.Text("title", request.Title, false, 200);
        if (v.HasErrors) return v.ToResult();
        var result = await assistant.CreateConversationAsync(userId, request with { Title = title }, cancellationToken);
        return result is null ? Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Conversation could not be created.") : Results.Created($"/api/assistant/conversations/{result.Id}", result);
    }

    private static async Task<IResult> GetConversations(ClaimsPrincipal principal, AppDbContext db, IAssistantService assistant, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        var v = new FieldErrors();
        if (page < 1) v.Add("page", "page must be at least 1.");
        if (pageSize is < 1 or > 100) v.Add("pageSize", "pageSize must be between 1 and 100.");
        if (v.HasErrors) return v.ToResult();
        return Results.Ok(await assistant.GetConversationsAsync(userId, page, pageSize, cancellationToken));
    }

    private static async Task<IResult> GetMessages(int conversationId, ClaimsPrincipal principal, AppDbContext db, IAssistantService assistant, int page = 1, int pageSize = 50, CancellationToken cancellationToken = default)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        var v = new FieldErrors();
        if (conversationId <= 0) v.Add("conversationId", "conversationId must be positive.");
        if (page < 1) v.Add("page", "page must be at least 1.");
        if (pageSize is < 1 or > 100) v.Add("pageSize", "pageSize must be between 1 and 100.");
        if (v.HasErrors) return v.ToResult();
        var result = await assistant.GetMessagesAsync(userId, conversationId, page, pageSize, cancellationToken);
        return result is null ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Conversation not found.") : Results.Ok(result);
    }

    private static async Task<IResult> SendMessage(int conversationId, SendAssistantMessageRequest request, ClaimsPrincipal principal, AppDbContext db, IAssistantService assistant, CancellationToken cancellationToken)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        var v = new FieldErrors();
        var content = v.Text("content", request.Content, true, 4000);
        if (conversationId <= 0) v.Add("conversationId", "conversationId must be positive.");
        if (request.OpportunityId is <= 0) v.Add("opportunityId", "opportunityId must be positive.");
        if (request.ProposalId is <= 0) v.Add("proposalId", "proposalId must be positive.");
        if (v.HasErrors) return v.ToResult();

        try
        {
            var result = await assistant.SendMessageAsync(userId, conversationId, request with { Content = content }, cancellationToken);
            return result is null
                ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Conversation, opportunity or proposal not found.")
                : Results.Ok(result);
        }
        catch (AssistantProviderException ex)
        {
            return ProviderProblem(ex.Failure);
        }
    }

    private static async Task<IResult> DeleteConversation(int conversationId, ClaimsPrincipal principal, AppDbContext db, IAssistantService assistant, CancellationToken cancellationToken)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        var deleted = await assistant.DeleteConversationAsync(userId, conversationId, cancellationToken);
        return deleted ? Results.NoContent() : Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Conversation not found.");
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
