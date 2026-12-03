using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Models;

namespace FreelanceRadar.Endpoints;

public static class CvAnalysisEndpoints
{
    private const int MaxJsonLength = 100_000;

    private const string EmptyDraft =
        "{\"summary\":null,\"tracks\":[],\"skills\":[],\"experiences\":[],\"education\":[],\"certifications\":[],\"projects\":[]}";

    private static readonly HashSet<string> ArrayKeys = new(StringComparer.Ordinal)
    {
        "tracks", "skills", "experiences", "education", "certifications", "projects"
    };

    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/analysis", Start).Produces<CvAnalysisResponse>();
        group.MapGet("/analysis", Get).Produces<CvAnalysisResponse>();
        group.MapPut("/analysis", Update).Produces<CvAnalysisResponse>();
        group.MapPost("/analysis/confirm", Confirm).Produces<CvAnalysisResponse>();
        group.MapPost("/analysis/discard", Discard).Produces<CvAnalysisResponse>();
    }

    private static Guid? GetUserId(ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private static Task<CvAnalysis?> LoadAsync(AppDbContext db, Guid userId) =>
        db.CvAnalyses
            .Include(a => a.CvFile)
            .Where(a => a.CvFile.UserId == userId)
            .OrderByDescending(a => a.CvFile.CreatedAt)
            .FirstOrDefaultAsync();

    private static object ToDto(CvAnalysis a) => new
    {
        Status = a.Status.ToString(),
        ExtractedData = a.ExtractedDataJson is null
            ? (JsonElement?)null
            : JsonSerializer.Deserialize<JsonElement>(a.ExtractedDataJson),
        a.ErrorMessage,
        a.CompletedAt,
        a.ConfirmedAt
    };

    private static IResult NotFound() =>
        Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "No CV analysis found. Upload a CV first.");

    private static IResult Conflict(string title) =>
        Results.Problem(statusCode: StatusCodes.Status409Conflict, title: title);

    private static async Task<IResult> Start(ClaimsPrincipal user, AppDbContext db)
    {
        var userId = GetUserId(user);
        if (userId is null) return Results.Unauthorized();

        var analysis = await LoadAsync(db, userId.Value);
        if (analysis is null) return NotFound();

        if (analysis.Status == CvAnalysisStatus.Processing)
            return Conflict("Analysis is already running.");
        if (analysis.Status == CvAnalysisStatus.Confirmed)
            return Conflict("Analysis is already confirmed. Upload a new CV to analyze again.");

        analysis.Status = CvAnalysisStatus.Completed;
        analysis.ExtractedDataJson = EmptyDraft;
        analysis.ErrorMessage = null;
        analysis.CompletedAt = DateTime.UtcNow;
        analysis.ConfirmedAt = null;
        analysis.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return Results.Ok(ToDto(analysis));
    }

    private static async Task<IResult> Get(ClaimsPrincipal user, AppDbContext db)
    {
        var userId = GetUserId(user);
        if (userId is null) return Results.Unauthorized();

        var analysis = await LoadAsync(db, userId.Value);
        return analysis is null ? NotFound() : Results.Ok(ToDto(analysis));
    }

    private static async Task<IResult> Update(JsonElement data, ClaimsPrincipal user, AppDbContext db)
    {
        var userId = GetUserId(user);
        if (userId is null) return Results.Unauthorized();

        var analysis = await LoadAsync(db, userId.Value);
        if (analysis is null) return NotFound();

        if (analysis.Status != CvAnalysisStatus.Completed)
            return Conflict("Only a completed analysis can be edited.");

        var raw = data.GetRawText();
        if (raw.Length > MaxJsonLength || !IsValidShape(data))
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid extracted data.");

        analysis.ExtractedDataJson = raw;
        analysis.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return Results.Ok(ToDto(analysis));
    }

    private static async Task<IResult> Confirm(ClaimsPrincipal user, AppDbContext db)
    {
        var userId = GetUserId(user);
        if (userId is null) return Results.Unauthorized();

        var analysis = await LoadAsync(db, userId.Value);
        if (analysis is null) return NotFound();

        if (analysis.Status != CvAnalysisStatus.Completed)
            return Conflict("Only a completed analysis can be confirmed.");

        var profile = await db.FreelancerProfiles.FirstOrDefaultAsync(p => p.UserId == userId.Value);
        if (profile is null)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Profile not found.");

        if (analysis.ExtractedDataJson is not null)
        {
            using var document = JsonDocument.Parse(analysis.ExtractedDataJson);
            if (document.RootElement.TryGetProperty("summary", out var summary))
                profile.Bio = summary.ValueKind == JsonValueKind.String ? summary.GetString() : null;
        }

        analysis.Status = CvAnalysisStatus.Confirmed;
        analysis.ConfirmedAt = DateTime.UtcNow;
        analysis.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return Results.Ok(ToDto(analysis));
    }

    private static async Task<IResult> Discard(ClaimsPrincipal user, AppDbContext db)
    {
        var userId = GetUserId(user);
        if (userId is null) return Results.Unauthorized();

        var analysis = await LoadAsync(db, userId.Value);
        if (analysis is null) return NotFound();

        if (analysis.Status == CvAnalysisStatus.Confirmed)
            return Conflict("A confirmed analysis cannot be discarded.");

        analysis.Status = CvAnalysisStatus.Discarded;
        analysis.ExtractedDataJson = null;
        analysis.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return Results.Ok(ToDto(analysis));
    }

    private static bool IsValidShape(JsonElement data)
    {
        if (data.ValueKind != JsonValueKind.Object) return false;

        foreach (var property in data.EnumerateObject())
        {
            if (property.Name == "summary")
            {
                if (property.Value.ValueKind is not (JsonValueKind.String or JsonValueKind.Null)) return false;
            }
            else if (ArrayKeys.Contains(property.Name))
            {
                if (property.Value.ValueKind != JsonValueKind.Array) return false;
            }
            else
            {
                return false;
            }
        }

        return true;
    }
}
