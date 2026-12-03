using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;

namespace FreelanceRadar.Endpoints;

public static class TrackEndpoints
{
    private const int MaxPageSize = 100;

    public static IEndpointRouteBuilder MapTrackEndpoints(this IEndpointRouteBuilder app)
    {
        var catalog = app.MapGroup("/tracks")
            .WithTags("Tracks")
            .RequireAuthorization(Policies.AuthenticatedUser);

        catalog.MapGet("/", GetCatalog).Produces<PagedResult<ProfessionalTrackResponse>>();

        var mine = app.MapGroup("/profile/me/tracks")
            .WithTags("Profile: Tracks")
            .RequireAuthorization(Policies.AuthenticatedUser);

        mine.MapGet("/", GetMine).Produces<PagedResult<UserTrackResponse>>();
        mine.MapPost("/", Add).Produces<UserTrackResponse>(StatusCodes.Status201Created).ProducesValidationProblem().ProducesProblem(StatusCodes.Status409Conflict);
        mine.MapPut("/{trackId:int}", UpdateLevel).Produces<UserTrackResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        mine.MapDelete("/{trackId:int}", Remove).Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static ExperienceLevel? CheckLevel(FieldErrors v, string? experienceLevel)
    {
        if (string.IsNullOrWhiteSpace(experienceLevel))
        {
            v.Add("experienceLevel", "experienceLevel is required.");
            return null;
        }
        if (experienceLevel == "Mid-Level") return ExperienceLevel.Mid;
        return v.EnumValue<ExperienceLevel>("experienceLevel", experienceLevel);
    }

    private static string ToExperienceLevel(ExperienceLevel level) =>
        level == ExperienceLevel.Mid ? "Mid-Level" : level.ToString();

    private static FieldErrors ValidatePagination(int page, int pageSize)
    {
        var v = new FieldErrors();
        if (page < 1) v.Add("page", "page must be at least 1.");
        if (pageSize is < 1 or > MaxPageSize) v.Add("pageSize", $"pageSize must be between 1 and {MaxPageSize}.");
        if (pageSize > 0 && page > int.MaxValue / pageSize)
            v.Add("page", "page is too large.");
        return v;
    }

    private static async Task<IResult> GetCatalog(AppDbContext db, int page = 1, int pageSize = 20)
    {
        var v = ValidatePagination(page, pageSize);
        if (v.HasErrors) return v.ToResult();

        var query = db.ProfessionalTracks.AsNoTracking();
        var totalCount = await query.CountAsync();
        var items = await query
            .OrderBy(t => t.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new ProfessionalTrackResponse(t.Id, t.Name, t.Slug))
            .ToListAsync();
        return Results.Ok(new PagedResult<ProfessionalTrackResponse>(items, page, pageSize, totalCount));
    }

    private static async Task<IResult> GetMine(
        ClaimsPrincipal principal,
        AppDbContext db,
        int page = 1,
        int pageSize = 20)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = ValidatePagination(page, pageSize);
        if (v.HasErrors) return v.ToResult();

        var query = db.UserProfessionalTracks.AsNoTracking()
            .Where(t => t.UserId == userId);
        var totalCount = await query.CountAsync();
        var rows = await query
            .OrderBy(t => t.ProfessionalTrack.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new { t.ProfessionalTrackId, t.ProfessionalTrack.Name, t.ProfessionalTrack.Slug, t.Level })
            .ToListAsync();

        return Results.Ok(new PagedResult<UserTrackResponse>(
            rows.Select(t => new UserTrackResponse(
                t.ProfessionalTrackId, t.Name, t.Slug, ToExperienceLevel(t.Level))).ToList(),
            page, pageSize, totalCount));
    }

    private static async Task<IResult> Add(AddTrackRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = new FieldErrors();
        var level = CheckLevel(v, request.ExperienceLevel);
        if (request.TrackId <= 0) v.Add("trackId", "trackId is required.");
        if (v.HasErrors) return v.ToResult();

        var track = await db.ProfessionalTracks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == request.TrackId);
        if (track is null) return FieldErrors.Single("trackId", "Unknown trackId.");

        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();

        var exists = await db.UserProfessionalTracks.AnyAsync(t => t.UserId == userId && t.ProfessionalTrackId == request.TrackId);
        if (exists) return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Track already added.");

        db.UserProfessionalTracks.Add(new UserProfessionalTrack
        {
            UserId = userId,
            ProfessionalTrackId = request.TrackId,
            Level = level!.Value
        });

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Track already added.");
        }

        return Results.Created($"/api/profile/me/tracks/{track.Id}",
            new UserTrackResponse(track.Id, track.Name, track.Slug, ToExperienceLevel(level.Value)));
    }

    private static async Task<IResult> UpdateLevel(int trackId, UpdateTrackRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = new FieldErrors();
        var level = CheckLevel(v, request.ExperienceLevel);
        if (v.HasErrors) return v.ToResult();

        var entity = await db.UserProfessionalTracks
            .Include(t => t.ProfessionalTrack)
            .FirstOrDefaultAsync(t => t.UserId == userId && t.ProfessionalTrackId == trackId);
        if (entity is null) return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Track not found.");

        entity.Level = level!.Value;
        await db.SaveChangesAsync();

        return Results.Ok(new UserTrackResponse(entity.ProfessionalTrackId, entity.ProfessionalTrack.Name,
            entity.ProfessionalTrack.Slug, ToExperienceLevel(entity.Level)));
    }

    private static async Task<IResult> Remove(int trackId, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var entity = await db.UserProfessionalTracks
            .FirstOrDefaultAsync(t => t.UserId == userId && t.ProfessionalTrackId == trackId);
        if (entity is null) return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Track not found.");

        db.UserProfessionalTracks.Remove(entity);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
}
