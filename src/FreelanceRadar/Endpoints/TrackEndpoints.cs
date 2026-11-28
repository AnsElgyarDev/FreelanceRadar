using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;

namespace FreelanceRadar.Endpoints;

public static class TrackEndpoints
{
    public static IEndpointRouteBuilder MapTrackEndpoints(this IEndpointRouteBuilder app)
    {
        var catalog = app.MapGroup("/tracks")
            .WithTags("Tracks")
            .RequireAuthorization(Policies.AuthenticatedUser);

        catalog.MapGet("/", GetCatalog).Produces<List<ProfessionalTrackResponse>>();

        var mine = app.MapGroup("/profile/me/tracks")
            .WithTags("Profile: Tracks")
            .RequireAuthorization(Policies.AuthenticatedUser);

        mine.MapGet("/", GetMine).Produces<List<UserTrackResponse>>();
        mine.MapPost("/", Add).Produces<UserTrackResponse>(StatusCodes.Status201Created).ProducesValidationProblem().ProducesProblem(StatusCodes.Status409Conflict);
        mine.MapPut("/{trackId:int}", UpdateLevel).Produces<UserTrackResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        mine.MapDelete("/{trackId:int}", Remove).Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static ExperienceLevel? CheckLevel(FieldErrors v, string? level)
    {
        if (string.IsNullOrWhiteSpace(level))
        {
            v.Add("level", "level is required.");
            return null;
        }
        return v.EnumValue<ExperienceLevel>("level", level);
    }

    private static async Task<IResult> GetCatalog(AppDbContext db)
    {
        var items = await db.ProfessionalTracks.AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new ProfessionalTrackResponse(t.Id, t.Name, t.Slug))
            .ToListAsync();
        return Results.Ok(items);
    }

    private static async Task<IResult> GetMine(ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var rows = await db.UserProfessionalTracks.AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.ProfessionalTrack.Name)
            .Select(t => new { t.ProfessionalTrackId, t.ProfessionalTrack.Name, t.ProfessionalTrack.Slug, t.Level })
            .ToListAsync();

        return Results.Ok(rows
            .Select(t => new UserTrackResponse(t.ProfessionalTrackId, t.Name, t.Slug, t.Level.ToString()))
            .ToList());
    }

    private static async Task<IResult> Add(AddTrackRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = new FieldErrors();
        var level = CheckLevel(v, request.Level);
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
            new UserTrackResponse(track.Id, track.Name, track.Slug, level.Value.ToString()));
    }

    private static async Task<IResult> UpdateLevel(int trackId, UpdateTrackRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = new FieldErrors();
        var level = CheckLevel(v, request.Level);
        if (v.HasErrors) return v.ToResult();

        var entity = await db.UserProfessionalTracks
            .Include(t => t.ProfessionalTrack)
            .FirstOrDefaultAsync(t => t.UserId == userId && t.ProfessionalTrackId == trackId);
        if (entity is null) return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Track not found.");

        entity.Level = level!.Value;
        await db.SaveChangesAsync();

        return Results.Ok(new UserTrackResponse(entity.ProfessionalTrackId, entity.ProfessionalTrack.Name,
            entity.ProfessionalTrack.Slug, entity.Level.ToString()));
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
