using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;

namespace FreelanceRadar.Endpoints;

public static class ApplicationEndpoints
{
    public static IEndpointRouteBuilder MapApplicationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/applications")
            .WithTags("Applications")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/", GetAll);
        group.MapPost("/", Create);
        group.MapPost("/manual", CreateManual);
        group.MapGet("/stats", GetStats);
        group.MapGet("/{id:int}", GetById);
        group.MapPut("/{id:int}/status", UpdateStatus);
        group.MapPut("/{id:int}/notes", UpdateNotes);
        group.MapDelete("/{id:int}", Remove);

        return app;
    }

    private static ApplicationResponse ToResponse(Application application) => new(
        application.Id,
        application.OpportunityId,
        application.PlatformId,
        application.Platform?.DisplayName,
        application.ProjectTitleSnapshot,
        application.ProjectDescriptionSnapshot,
        application.ProjectUrl,
        application.BudgetMinSnapshot,
        application.BudgetMaxSnapshot,
        application.CurrencySnapshot,
        application.BudgetTypeSnapshot?.ToString(),
        application.ApplicationDate,
        application.SubmittedProposalSnapshot,
        application.Status.ToString(),
        application.SourceType.ToString(),
        application.StatusSource.ToString(),
        application.LastStatusUpdateAt,
        application.Notes,
        application.CreatedAt,
        application.UpdatedAt);

    private static ApplicationStatus? CheckStatus(FieldErrors errors, string field, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add(field, $"{field} is required.");
            return null;
        }

        return errors.EnumValue<ApplicationStatus>(field, value);
    }

    private static async Task<IResult> GetAll(
        ClaimsPrincipal principal,
        AppDbContext db,
        int page = 1,
        int pageSize = 20,
        string? search = null,
        string? status = null,
        int? platformId = null,
        string? sourceType = null,
        DateTime? applicationDateFrom = null,
        DateTime? applicationDateTo = null,
        string sort = "newest")
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = new FieldErrors();
        if (page < 1) v.Add("page", "page must be at least 1.");
        if (pageSize is < 1 or > 100) v.Add("pageSize", "pageSize must be between 1 and 100.");
        if (pageSize > 0 && page > int.MaxValue / pageSize) v.Add("page", "page is too large.");
        var searchText = v.Text("search", search, false, 200);

        ApplicationStatus? statusValue = null;
        if (!string.IsNullOrWhiteSpace(status))
            statusValue = v.EnumValue<ApplicationStatus>("status", status);

        ApplicationSourceType? sourceValue = null;
        if (!string.IsNullOrWhiteSpace(sourceType))
            sourceValue = v.EnumValue<ApplicationSourceType>("sourceType", sourceType);

        if (platformId is not null && platformId <= 0)
            v.Add("platformId", "platformId must be a positive integer.");
        if (applicationDateFrom is not null && applicationDateTo is not null
            && applicationDateFrom > applicationDateTo)
        {
            v.Add("applicationDateFrom", "applicationDateFrom must be on or before applicationDateTo.");
        }

        var allowedSorts = new[] { "newest", "oldest", "title", "status" };
        if (!allowedSorts.Contains(sort))
            v.Add("sort", "sort must be one of: newest, oldest, title, status.");
        if (v.HasErrors) return v.ToResult();

        IQueryable<Application> query = db.Applications.AsNoTracking()
            .Where(a => a.UserId == userId)
            .Include(a => a.Platform);

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var term = searchText.ToLowerInvariant();
            query = query.Where(a => a.ProjectTitleSnapshot.ToLower().Contains(term)
                || (a.Notes != null && a.Notes.ToLower().Contains(term))
                || (a.Platform != null && a.Platform.DisplayName.ToLower().Contains(term)));
        }
        if (statusValue is not null)
            query = query.Where(a => a.Status == statusValue.Value);
        if (platformId is not null)
            query = query.Where(a => a.PlatformId == platformId.Value);
        if (sourceValue is not null)
            query = query.Where(a => a.SourceType == sourceValue.Value);
        if (applicationDateFrom is not null)
            query = query.Where(a => a.ApplicationDate >= applicationDateFrom.Value);
        if (applicationDateTo is not null)
            query = query.Where(a => a.ApplicationDate <= applicationDateTo.Value);

        var totalCount = await query.CountAsync();
        query = sort switch
        {
            "oldest" => query.OrderBy(a => a.ApplicationDate).ThenBy(a => a.Id),
            "title" => query.OrderBy(a => a.ProjectTitleSnapshot).ThenByDescending(a => a.ApplicationDate),
            "status" => query.OrderBy(a => a.Status).ThenByDescending(a => a.ApplicationDate),
            _ => query.OrderByDescending(a => a.ApplicationDate).ThenByDescending(a => a.Id)
        };

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Results.Ok(new PagedResult<ApplicationResponse>(
            items.Select(ToResponse).ToList(), page, pageSize, totalCount));
    }

    private static async Task<IResult> Create(
        CreateApplicationRequest request,
        ClaimsPrincipal principal,
        AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (request.OpportunityId <= 0)
            return FieldErrors.Single("opportunityId", "opportunityId must be a positive integer.");
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();

        var v = new FieldErrors();
        var proposal = v.Text("submittedProposal", request.SubmittedProposal, false, 10000);
        var notes = v.Text("notes", request.Notes, false, 2000);
        var status = string.IsNullOrWhiteSpace(request.Status)
            ? ApplicationStatus.UnderReview
            : v.EnumValue<ApplicationStatus>("status", request.Status);
        if (v.HasErrors) return v.ToResult();

        var opportunity = await db.Opportunities.AsNoTracking()
            .Include(o => o.Platform)
            .Where(o => o.Id == request.OpportunityId && o.IsActive)
            .FirstOrDefaultAsync();
        if (opportunity is null)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Opportunity not found.");

        if (await db.Applications.AnyAsync(a =>
                a.UserId == userId && a.OpportunityId == opportunity.Id))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "An application for this opportunity already exists.");
        }

        var now = DateTime.UtcNow;
        var applicationDate = request.ApplicationDate ?? now;
        var application = new Application
        {
            UserId = userId,
            OpportunityId = opportunity.Id,
            PlatformId = opportunity.PlatformId,
            ProjectTitleSnapshot = opportunity.Title,
            ProjectDescriptionSnapshot = opportunity.Description,
            ProjectUrl = opportunity.ProjectUrl,
            BudgetMinSnapshot = opportunity.BudgetMin,
            BudgetMaxSnapshot = opportunity.BudgetMax,
            CurrencySnapshot = opportunity.Currency,
            BudgetTypeSnapshot = opportunity.BudgetType,
            ApplicationDate = applicationDate,
            SubmittedProposalSnapshot = proposal,
            Status = status!.Value,
            SourceType = ApplicationSourceType.SubmittedThroughFreelanceRadar,
            StatusSource = ApplicationStatusSource.Manual,
            LastStatusUpdateAt = now,
            Notes = notes
        };

        db.Applications.Add(application);
        await db.SaveChangesAsync();

        return Results.Created($"/api/applications/{application.Id}", ToResponse(application));
    }

    private static async Task<IResult> CreateManual(
        CreateManualApplicationRequest request,
        ClaimsPrincipal principal,
        AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = new FieldErrors();
        var title = v.Text("projectTitle", request.ProjectTitle, true, 300);
        var projectUrl = v.Url("projectUrl", request.ProjectUrl);
        if (projectUrl is null)
            v.Add("projectUrl", "projectUrl is required.");
        var projectDescription = v.Text("projectDescription", request.ProjectDescription, false, 10000);
        var proposal = v.Text("submittedProposal", request.SubmittedProposal, true, 10000);
        var notes = v.Text("notes", request.Notes, false, 2000);
        var status = CheckStatus(v, "status", request.Status);
        var budgetType = string.IsNullOrWhiteSpace(request.BudgetType)
            ? null
            : v.EnumValue<OpportunityBudgetType>("budgetType", request.BudgetType);
        if (request.PlatformId <= 0)
            v.Add("platformId", "platformId must be a positive integer.");
        if (request.OpportunityId is <= 0)
            v.Add("opportunityId", "opportunityId must be a positive integer.");
        if (request.ApplicationDate is null)
            v.Add("applicationDate", "applicationDate is required.");

        if (request.BudgetMin is null && request.BudgetMax is null)
            v.Add("budgetMin", "budgetMin or budgetMax is required.");
        v.Money("budgetMin", request.BudgetMin);
        v.Money("budgetMax", request.BudgetMax);
        if (request.BudgetMin is not null && request.BudgetMax is not null
            && request.BudgetMin > request.BudgetMax)
        {
            v.Add("budgetMin", "budgetMin must be less than or equal to budgetMax.");
        }

        var currency = request.Currency?.Trim().ToUpperInvariant();
        if (!string.IsNullOrEmpty(currency) && (currency.Length != 3 || currency.Any(c => c is < 'A' or > 'Z')))
            v.Add("currency", "currency must be 3 English letters.");
        if ((request.BudgetMin is not null || request.BudgetMax is not null) && string.IsNullOrEmpty(currency))
            v.Add("currency", "currency is required when a budget is given.");
        if (v.HasErrors) return v.ToResult();

        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        var platformExists = await db.Platforms.AsNoTracking()
            .AnyAsync(p => p.Id == request.PlatformId);
        if (!platformExists)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Platform not found.");

        if (request.OpportunityId is not null)
        {
            var opportunityPlatformId = await db.Opportunities.AsNoTracking()
                .Where(o => o.Id == request.OpportunityId.Value)
                .Select(o => (int?)o.PlatformId)
                .FirstOrDefaultAsync();
            if (opportunityPlatformId is null && !await db.Opportunities.AnyAsync(o => o.Id == request.OpportunityId.Value))
                return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Opportunity not found.");
            if (opportunityPlatformId != request.PlatformId)
                return FieldErrors.Single("platformId", "platformId must match the linked opportunity.");
            if (await db.Applications.AnyAsync(a =>
                    a.UserId == userId && a.OpportunityId == request.OpportunityId.Value))
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "An application for this opportunity already exists.");
            }
        }

        var application = new Application
        {
            UserId = userId,
            OpportunityId = request.OpportunityId,
            PlatformId = request.PlatformId,
            ProjectTitleSnapshot = title!,
            ProjectDescriptionSnapshot = projectDescription,
            ProjectUrl = projectUrl,
            BudgetMinSnapshot = request.BudgetMin,
            BudgetMaxSnapshot = request.BudgetMax,
            CurrencySnapshot = currency,
            BudgetTypeSnapshot = budgetType,
            ApplicationDate = request.ApplicationDate!.Value,
            SubmittedProposalSnapshot = proposal,
            Status = status!.Value,
            SourceType = ApplicationSourceType.ExternalManualEntry,
            StatusSource = ApplicationStatusSource.Manual,
            LastStatusUpdateAt = DateTime.UtcNow,
            Notes = notes
        };

        db.Applications.Add(application);
        await db.SaveChangesAsync();

        return Results.Created($"/api/applications/{application.Id}", ToResponse(application));
    }

    private static async Task<IResult> GetById(int id, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var application = await db.Applications.AsNoTracking()
            .Include(a => a.Platform)
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
        return application is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Application not found.")
            : Results.Ok(ToResponse(application));
    }

    private static async Task<IResult> UpdateStatus(
        int id,
        UpdateApplicationStatusRequest request,
        ClaimsPrincipal principal,
        AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        var v = new FieldErrors();
        var status = CheckStatus(v, "status", request.Status);
        if (v.HasErrors) return v.ToResult();

        var application = await db.Applications.Include(a => a.Platform)
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
        if (application is null)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Application not found.");

        var now = DateTime.UtcNow;
        if (application.Status != status!.Value)
        {
            application.Status = status.Value;
            application.StatusSource = ApplicationStatusSource.Manual;
            application.LastStatusUpdateAt = now;
        }
        application.UpdatedAt = now;
        await db.SaveChangesAsync();
        return Results.Ok(ToResponse(application));
    }

    private static async Task<IResult> UpdateNotes(
        int id,
        UpdateApplicationNotesRequest request,
        ClaimsPrincipal principal,
        AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        var v = new FieldErrors();
        var notes = v.Text("notes", request.Notes, false, 2000);
        if (v.HasErrors) return v.ToResult();

        var application = await db.Applications.Include(a => a.Platform)
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
        if (application is null)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Application not found.");

        application.Notes = notes;
        application.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Results.Ok(ToResponse(application));
    }

    private static async Task<IResult> Remove(int id, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var application = await db.Applications
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
        if (application is null)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Application not found.");

        db.Applications.Remove(application);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> GetStats(ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var query = db.Applications.AsNoTracking().Where(a => a.UserId == userId);
        var total = await query.CountAsync();
        var accepted = await query.CountAsync(a => a.Status == ApplicationStatus.Accepted);
        var underReview = await query.CountAsync(a => a.Status == ApplicationStatus.UnderReview);
        var rejected = await query.CountAsync(a => a.Status == ApplicationStatus.Rejected);

        return Results.Ok(new ApplicationStats(total, accepted, underReview, rejected));
    }
}
