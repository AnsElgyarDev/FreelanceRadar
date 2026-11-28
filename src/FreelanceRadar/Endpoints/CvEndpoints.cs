using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Models;

namespace FreelanceRadar.Endpoints;

public static class CvEndpoints
{
    private const long MaxBytes = 5 * 1024 * 1024;

    private static readonly Dictionary<string, string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
    };

    public static IEndpointRouteBuilder MapCvEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/cv").WithTags("CV").RequireAuthorization();

        group.MapPost("/", Upload).DisableAntiforgery();
        group.MapGet("/", Get);
        group.MapGet("/file", Download);
        group.MapDelete("/", Delete);
        CvAnalysisEndpoints.Map(group);
        return app;
    }

    private static Guid? GetUserId(ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private static string Root(IWebHostEnvironment env) =>
        Path.Combine(env.ContentRootPath, "uploads");

    private static object ToDto(CvFile cv) => new
    {
        cv.Id,
        FileName = cv.OriginalFileName,
        cv.ContentType,
        cv.SizeBytes,
        UploadedAt = cv.CreatedAt,
        Analysis = cv.Analysis is null ? null : new
        {
            Status = cv.Analysis.Status.ToString(),
            cv.Analysis.CompletedAt,
            cv.Analysis.ConfirmedAt
        }
    };

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch (IOException) { }
    }

    private static async Task<IResult> Upload(
        IFormFile? file, ClaimsPrincipal user, AppDbContext db, IWebHostEnvironment env)
    {
        var userId = GetUserId(user);
        if (userId is null) return Results.Unauthorized();

        if (file is null || file.Length == 0)
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "A CV file is required.");

        if (file.Length > MaxBytes)
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "File is too large. Maximum is 5 MB.");

        var ext = Path.GetExtension(file.FileName);
        if (!Allowed.TryGetValue(ext, out var contentType))
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Only PDF and DOCX files are allowed.");

        var header = new byte[4];
        await using (var probe = file.OpenReadStream())
        {
            var read = await probe.ReadAsync(header.AsMemory(0, 4));
            if (read < 4)
                return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "File content is invalid.");
        }

        var isPdf = header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46;
        var isZip = header[0] == 0x50 && header[1] == 0x4B;
        if ((ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase) && !isPdf)
            || (ext.Equals(".docx", StringComparison.OrdinalIgnoreCase) && !isZip))
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "File content does not match its type.");

        var relative = Path.Combine("cv", userId.Value.ToString(), $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}");
        var fullPath = Path.Combine(Root(env), relative);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using (var target = File.Create(fullPath))
        await using (var source = file.OpenReadStream())
        {
            await source.CopyToAsync(target);
        }

        var originalName = Path.GetFileName(file.FileName);
        if (originalName.Length > 200) originalName = originalName[^200..];

        var old = await db.CvFiles
            .Include(c => c.Analysis)
            .Where(c => c.UserId == userId.Value)
            .ToListAsync();

        var oldPaths = old.Select(c => Path.Combine(Root(env), c.StoragePath)).ToList();
        db.CvAnalyses.RemoveRange(old.Where(c => c.Analysis is not null).Select(c => c.Analysis!));
        db.CvFiles.RemoveRange(old);

        var cv = new CvFile
        {
            UserId = userId.Value,
            OriginalFileName = originalName,
            StoragePath = relative,
            ContentType = contentType,
            SizeBytes = file.Length,
            Analysis = new CvAnalysis()
        };
        db.CvFiles.Add(cv);

        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            TryDelete(fullPath);
            throw;
        }

        foreach (var p in oldPaths) TryDelete(p);

        return Results.Ok(ToDto(cv));
    }

    private static async Task<IResult> Get(ClaimsPrincipal user, AppDbContext db)
    {
        var userId = GetUserId(user);
        if (userId is null) return Results.Unauthorized();

        var cv = await db.CvFiles
            .Include(c => c.Analysis)
            .Where(c => c.UserId == userId.Value)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync();

        return cv is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "No CV uploaded.")
            : Results.Ok(ToDto(cv));
    }

    private static async Task<IResult> Download(ClaimsPrincipal user, AppDbContext db, IWebHostEnvironment env)
    {
        var userId = GetUserId(user);
        if (userId is null) return Results.Unauthorized();

        var cv = await db.CvFiles
            .Where(c => c.UserId == userId.Value)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync();

        if (cv is null)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "No CV uploaded.");

        var fullPath = Path.GetFullPath(Path.Combine(Root(env), cv.StoragePath));
        if (!fullPath.StartsWith(Path.GetFullPath(Root(env)), StringComparison.Ordinal) || !File.Exists(fullPath))
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "CV file not found.");

        return Results.File(fullPath, cv.ContentType, cv.OriginalFileName);
    }

    private static async Task<IResult> Delete(ClaimsPrincipal user, AppDbContext db, IWebHostEnvironment env)
    {
        var userId = GetUserId(user);
        if (userId is null) return Results.Unauthorized();

        var files = await db.CvFiles
            .Include(c => c.Analysis)
            .Where(c => c.UserId == userId.Value)
            .ToListAsync();

        if (files.Count == 0)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "No CV uploaded.");

        var paths = files.Select(c => Path.Combine(Root(env), c.StoragePath)).ToList();
        db.CvAnalyses.RemoveRange(files.Where(c => c.Analysis is not null).Select(c => c.Analysis!));
        db.CvFiles.RemoveRange(files);
        await db.SaveChangesAsync();

        foreach (var p in paths) TryDelete(p);

        return Results.NoContent();
    }
}
