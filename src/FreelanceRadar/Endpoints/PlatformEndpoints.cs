using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;

namespace FreelanceRadar.Endpoints;

public static class PlatformEndpoints
{
    public static IEndpointRouteBuilder MapPlatformEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGroup("/platforms")
            .WithTags("Platforms")
            .RequireAuthorization(Policies.AuthenticatedUser)
            .MapGet("/", GetPlatforms);

        app.MapGroup("/profile/me/platform-connections")
            .WithTags("Profile: Platforms")
            .RequireAuthorization(Policies.AuthenticatedUser)
            .MapGet("/", GetMyConnections);

        return app;
    }

    private static async Task<IResult> GetPlatforms(AppDbContext db, int page = 1, int pageSize = 20)
    {
        var v = new FieldErrors();
        if (page < 1) v.Add("page", "page must be at least 1.");
        if (pageSize is < 1 or > 100) v.Add("pageSize", "pageSize must be between 1 and 100.");
        if (v.HasErrors) return v.ToResult();

        var query = db.Platforms.AsNoTracking().Where(p => p.IsEnabled);
        var totalCount = await query.CountAsync();
        var items = await query
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PlatformResponse(
                p.Id,
                p.Name,
                p.DisplayName,
                p.Slug,
                p.LogoUrl,
                p.Description,
                p.IntegrationStatus.ToString(),
                p.IsEnabled,
                p.IsOfficialIntegrationAvailable))
            .ToListAsync();

        return Results.Ok(new PagedResult<PlatformResponse>(items, page, pageSize, totalCount));
    }

    private static async Task<IResult> GetMyConnections(
        ClaimsPrincipal principal,
        AppDbContext db,
        int page = 1,
        int pageSize = 20)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = new FieldErrors();
        if (page < 1) v.Add("page", "page must be at least 1.");
        if (pageSize is < 1 or > 100) v.Add("pageSize", "pageSize must be between 1 and 100.");
        if (v.HasErrors) return v.ToResult();

        var query = db.UserPlatformConnections.AsNoTracking().Where(c => c.UserId == userId);
        var totalCount = await query.CountAsync();
        var items = await query
            .OrderBy(c => c.Platform.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new PlatformConnectionResponse(
                c.Id,
                c.PlatformId,
                c.Platform.Name,
                c.Platform.DisplayName,
                c.Platform.Slug,
                c.ConnectionMethod.ToString(),
                c.ConnectionStatus.ToString(),
                c.ExternalAccountReference,
                c.LastSyncAt,
                c.LastError,
                c.CreatedAt,
                c.UpdatedAt))
            .ToListAsync();

        return Results.Ok(new PagedResult<PlatformConnectionResponse>(items, page, pageSize, totalCount));
    }
}
