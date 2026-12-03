using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;

namespace FreelanceRadar.Endpoints;

public static class CertificationEndpoints
{
    private const int MaxPerUser = 50;
    private const int MaxPageSize = 100;

    public static IEndpointRouteBuilder MapCertificationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/profile/me/certifications")
            .WithTags("Profile: Certifications")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/", GetAll).Produces<PagedResult<CertificationResponse>>();
        group.MapPost("/", Create).Produces<CertificationResponse>(StatusCodes.Status201Created).ProducesValidationProblem();
        group.MapPut("/{id:int}", Update).Produces<CertificationResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/{id:int}", Remove).Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static FieldErrors Check(CertificationRequest r, out string? name, out string? organization,
        out string? credentialId, out string? credentialUrl)
    {
        var v = new FieldErrors();
        name = v.Text("certificateName", r.CertificateName, true, 200);
        organization = v.Text("issuingOrganization", r.IssuingOrganization, false, 200);
        credentialId = v.Text("credentialId", r.CredentialId, false, 100);
        credentialUrl = v.Url("credentialUrl", r.CredentialUrl);
        if (r.IssueDate is not null && r.ExpiryDate is not null && r.ExpiryDate < r.IssueDate)
            v.Add("expiryDate", "expiryDate must be on or after issueDate.");
        return v;
    }

    private static CertificationResponse ToResponse(Certification c) =>
        new(c.Id, c.CertificateName, c.IssuingOrganization, c.IssueDate, c.ExpiryDate, c.CredentialId,
            c.CredentialUrl, c.CreatedAt, c.UpdatedAt);

    private static async Task<IResult> GetAll(
        ClaimsPrincipal principal,
        AppDbContext db,
        int page = 1,
        int pageSize = 20)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = new FieldErrors();
        if (page < 1) v.Add("page", "page must be at least 1.");
        if (pageSize is < 1 or > MaxPageSize) v.Add("pageSize", $"pageSize must be between 1 and {MaxPageSize}.");
        if (pageSize > 0 && page > int.MaxValue / pageSize)
            v.Add("page", "page is too large.");
        if (v.HasErrors) return v.ToResult();

        var query = db.Certifications.AsNoTracking()
            .Where(c => c.UserId == userId);
        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(c => c.IssueDate)
            .ThenByDescending(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CertificationResponse(c.Id, c.CertificateName, c.IssuingOrganization, c.IssueDate,
                c.ExpiryDate, c.CredentialId, c.CredentialUrl, c.CreatedAt, c.UpdatedAt))
            .ToListAsync();
        return Results.Ok(new PagedResult<CertificationResponse>(items, page, pageSize, totalCount));
    }

    private static async Task<IResult> Create(CertificationRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = Check(request, out var name, out var organization, out var credentialId, out var credentialUrl);
        if (v.HasErrors) return v.ToResult();

        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        if (await db.Certifications.CountAsync(c => c.UserId == userId) >= MaxPerUser)
            return FieldErrors.Single("certifications", $"At most {MaxPerUser} certifications.");

        var entity = new Certification
        {
            UserId = userId,
            CertificateName = name!,
            IssuingOrganization = organization,
            IssueDate = request.IssueDate,
            ExpiryDate = request.ExpiryDate,
            CredentialId = credentialId,
            CredentialUrl = credentialUrl
        };
        db.Certifications.Add(entity);
        await db.SaveChangesAsync();

        return Results.Created($"/api/profile/me/certifications/{entity.Id}", ToResponse(entity));
    }

    private static async Task<IResult> Update(int id, CertificationRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = Check(request, out var name, out var organization, out var credentialId, out var credentialUrl);
        if (v.HasErrors) return v.ToResult();

        var entity = await db.Certifications.FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);
        if (entity is null) return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Certification not found.");

        entity.CertificateName = name!;
        entity.IssuingOrganization = organization;
        entity.IssueDate = request.IssueDate;
        entity.ExpiryDate = request.ExpiryDate;
        entity.CredentialId = credentialId;
        entity.CredentialUrl = credentialUrl;
        await db.SaveChangesAsync();

        return Results.Ok(ToResponse(entity));
    }

    private static async Task<IResult> Remove(int id, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var entity = await db.Certifications.FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);
        if (entity is null) return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Certification not found.");

        db.Certifications.Remove(entity);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
}
