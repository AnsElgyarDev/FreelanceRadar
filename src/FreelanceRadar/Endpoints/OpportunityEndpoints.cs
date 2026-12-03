using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;

namespace FreelanceRadar.Endpoints;

public static class OpportunityEndpoints
{
    public static IEndpointRouteBuilder MapOpportunityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/opportunities")
            .WithTags("Opportunities")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/", GetAll);
        group.MapGet("/recommended", GetRecommended);
        group.MapGet("/new", GetNew);
        group.MapGet("/stats", GetStats);
        group.MapGet("/{id:int}", GetDetails);
        group.MapGet("/{id:int}/skills", GetSkills);
        group.MapGet("/{id:int}/source", GetSource);

        return app;
    }

    private static OpportunitySummary ToSummary(Opportunity o) => new(
        o.Id,
        o.ExternalOpportunityId,
        o.PlatformId,
        o.Platform?.DisplayName,
        o.Platform?.Slug,
        o.Title,
        o.ProjectUrl,
        o.BudgetType.ToString(),
        o.BudgetMin,
        o.BudgetMax,
        o.Currency,
        o.ExperienceLevel?.ToString(),
        o.CategoryId,
        o.Category?.Name,
        o.ClientId,
        o.Client?.DisplayName,
        o.PublishedAt,
        o.CollectedAt,
        o.LastUpdatedAt,
        o.SourceType.ToString(),
        o.DataStatus.ToString(),
        o.IsActive);

    private static async Task<IResult> GetAll(
        ClaimsPrincipal principal,
        AppDbContext db,
        int page = 1,
        int pageSize = 20,
        string? search = null,
        int? skillId = null,
        int? categoryId = null,
        int? platformId = null,
        string? budgetType = null,
        decimal? budgetMin = null,
        decimal? budgetMax = null,
        string? currency = null,
        string? experienceLevel = null,
        DateTime? publishedFrom = null,
        DateTime? publishedTo = null,
        int? matchScoreMin = null,
        int? matchScoreMax = null,
        string sort = "newest")
    {
        var v = new FieldErrors();
        if (page < 1) v.Add("page", "page must be at least 1.");
        if (pageSize is < 1 or > 100) v.Add("pageSize", "pageSize must be between 1 and 100.");
        if (pageSize is >= 1 and <= 100 && page > int.MaxValue / pageSize)
            v.Add("page", "page is too large.");
        var searchText = v.Text("search", search, false, 200);

        OpportunityBudgetType? budget = null;
        if (!string.IsNullOrWhiteSpace(budgetType))
            budget = v.EnumValue<OpportunityBudgetType>("budgetType", budgetType);

        ExperienceLevel? experience = null;
        if (!string.IsNullOrWhiteSpace(experienceLevel))
            experience = v.EnumValue<ExperienceLevel>("experienceLevel", experienceLevel);

        v.Money("budgetMin", budgetMin);
        v.Money("budgetMax", budgetMax);
        if (budgetMin is not null && budgetMax is not null && budgetMin > budgetMax)
            v.Add("budgetMin", "budgetMin must be less than or equal to budgetMax.");

        var currencyCode = currency?.Trim().ToUpperInvariant();
        if (!string.IsNullOrEmpty(currencyCode) && (currencyCode.Length != 3 || currencyCode.Any(c => c is < 'A' or > 'Z')))
            v.Add("currency", "currency must be 3 English letters.");

        if (publishedFrom is not null && publishedTo is not null && publishedFrom > publishedTo)
            v.Add("publishedFrom", "publishedFrom must be on or before publishedTo.");

        if (matchScoreMin is < 0 or > 100) v.Add("matchScoreMin", "matchScoreMin must be between 0 and 100.");
        if (matchScoreMax is < 0 or > 100) v.Add("matchScoreMax", "matchScoreMax must be between 0 and 100.");
        if (matchScoreMin is not null && matchScoreMax is not null && matchScoreMin > matchScoreMax)
            v.Add("matchScoreMin", "matchScoreMin must be less than or equal to matchScoreMax.");

        var allowedSorts = new[] { "newest", "title", "budget-low", "budget-high" };
        if (!allowedSorts.Contains(sort))
            v.Add("sort", "sort must be one of: newest, title, budget-low, budget-high.");

        if (skillId is not null && skillId <= 0) v.Add("skillId", "skillId must be a positive integer.");
        if (categoryId is not null && categoryId <= 0) v.Add("categoryId", "categoryId must be a positive integer.");
        if (platformId is not null && platformId <= 0) v.Add("platformId", "platformId must be a positive integer.");
        if (v.HasErrors) return v.ToResult();

        var query = db.Opportunities.AsNoTracking()
            .Include(o => o.Platform)
            .Include(o => o.Category)
            .Include(o => o.Client)
            .Where(o => o.IsActive);

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var term = searchText.ToLower();
            query = query.Where(o => o.Title.ToLower().Contains(term)
                || o.Description.ToLower().Contains(term)
                || (o.Client != null && o.Client.DisplayName.ToLower().Contains(term)));
        }
        if (skillId is not null)
            query = query.Where(o => o.OpportunitySkills.Any(os => os.SkillId == skillId.Value));
        if (categoryId is not null)
            query = query.Where(o => o.CategoryId == categoryId.Value);
        if (platformId is not null)
            query = query.Where(o => o.PlatformId == platformId.Value);
        if (budget is not null)
            query = query.Where(o => o.BudgetType == budget.Value);
        if (budgetMin is not null)
            query = query.Where(o => o.BudgetMax == null || o.BudgetMax >= budgetMin.Value);
        if (budgetMax is not null)
            query = query.Where(o => o.BudgetMin == null || o.BudgetMin <= budgetMax.Value);
        if (!string.IsNullOrEmpty(currencyCode))
            query = query.Where(o => o.Currency == currencyCode);
        if (experience is not null)
            query = query.Where(o => o.ExperienceLevel == experience.Value);
        if (publishedFrom is not null)
            query = query.Where(o => o.PublishedAt != null && o.PublishedAt >= publishedFrom.Value);
        if (publishedTo is not null)
            query = query.Where(o => o.PublishedAt != null && o.PublishedAt <= publishedTo.Value);
        if (matchScoreMin is not null || matchScoreMax is not null)
        {
            if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
            query = query.Where(o => db.MatchResults.Any(m =>
                m.UserId == userId &&
                m.OpportunityId == o.Id &&
                (matchScoreMin == null || m.Score >= matchScoreMin.Value) &&
                (matchScoreMax == null || m.Score <= matchScoreMax.Value)));
        }

        var totalCount = await query.CountAsync();
        query = sort switch
        {
            "title" => query.OrderBy(o => o.Title),
            "budget-low" => query.OrderBy(o => o.BudgetMin).ThenByDescending(o => o.PublishedAt),
            "budget-high" => query.OrderByDescending(o => o.BudgetMax).ThenByDescending(o => o.PublishedAt),
            _ => query.OrderByDescending(o => o.PublishedAt).ThenByDescending(o => o.Id)
        };

        var rows = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Results.Ok(new PagedResult<OpportunitySummary>(rows.Select(ToSummary).ToList(), page, pageSize, totalCount));
    }

    private static async Task<IResult> GetRecommended(AppDbContext db, int page = 1, int pageSize = 20)
    {
        var v = new FieldErrors();
        if (page < 1) v.Add("page", "page must be at least 1.");
        if (pageSize is < 1 or > 100) v.Add("pageSize", "pageSize must be between 1 and 100.");
        if (pageSize is >= 1 and <= 100 && page > int.MaxValue / pageSize)
            v.Add("page", "page is too large.");
        if (v.HasErrors) return v.ToResult();

        var query = db.Opportunities.AsNoTracking()
            .Include(o => o.Platform).Include(o => o.Category).Include(o => o.Client)
            .Where(o => o.IsActive);
        var totalCount = await query.CountAsync();
        var rows = await query
            .OrderByDescending(o => o.PublishedAt).ThenByDescending(o => o.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return Results.Ok(new PagedResult<OpportunitySummary>(rows.Select(ToSummary).ToList(), page, pageSize, totalCount));
    }

    private static async Task<IResult> GetNew(AppDbContext db, int page = 1, int pageSize = 20)
    {
        var v = new FieldErrors();
        if (page < 1) v.Add("page", "page must be at least 1.");
        if (pageSize is < 1 or > 100) v.Add("pageSize", "pageSize must be between 1 and 100.");
        if (pageSize is >= 1 and <= 100 && page > int.MaxValue / pageSize)
            v.Add("page", "page is too large.");
        if (v.HasErrors) return v.ToResult();

        var cutoff = DateTime.UtcNow.AddDays(-7);
        var query = db.Opportunities.AsNoTracking()
            .Include(o => o.Platform).Include(o => o.Category).Include(o => o.Client)
            .Where(o => o.IsActive && o.PublishedAt != null && o.PublishedAt >= cutoff);
        var totalCount = await query.CountAsync();
        var rows = await query
            .OrderByDescending(o => o.PublishedAt).ThenByDescending(o => o.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return Results.Ok(new PagedResult<OpportunitySummary>(rows.Select(ToSummary).ToList(), page, pageSize, totalCount));
    }

    private static async Task<IResult> GetDetails(int id, AppDbContext db)
    {
        var o = await db.Opportunities.AsNoTracking()
            .Include(o => o.Platform).Include(o => o.Category).Include(o => o.Client)
            .Include(o => o.OpportunitySkills).ThenInclude(os => os.Skill)
            .FirstOrDefaultAsync(o => o.Id == id && o.IsActive);

        if (o is null) return Results.Problem(statusCode: 404, title: "Opportunity not found.");

        var detail = new OpportunityDetail(
            o.Id, o.ExternalOpportunityId, o.PlatformId, o.Platform?.DisplayName, o.Platform?.Slug,
            o.Title, o.Description, o.ProjectUrl, o.BudgetType.ToString(), o.BudgetMin, o.BudgetMax,
            o.Currency, o.ExperienceLevel?.ToString(), o.CategoryId, o.Category?.Name,
            o.ClientId, o.Client?.DisplayName, o.Client?.ProfileUrl, o.PublishedAt, o.CollectedAt,
            o.LastUpdatedAt, o.SourceType.ToString(), o.DataStatus.ToString(), o.IsActive,
            o.OpportunitySkills.OrderBy(os => os.Skill.Name)
                .Select(os => new OpportunitySkillResponse(os.SkillId, os.Skill.Name, os.IsRequired, os.MinimumLevel?.ToString()))
                .ToList());

        return Results.Ok(detail);
    }

    private static async Task<IResult> GetSkills(int id, AppDbContext db, int page = 1, int pageSize = 20)
    {
        var v = new FieldErrors();
        if (page < 1) v.Add("page", "page must be at least 1.");
        if (pageSize is < 1 or > 100) v.Add("pageSize", "pageSize must be between 1 and 100.");
        if (pageSize is >= 1 and <= 100 && page > int.MaxValue / pageSize)
            v.Add("page", "page is too large.");
        if (v.HasErrors) return v.ToResult();

        var query = db.OpportunitySkills.AsNoTracking()
            .Where(os => os.OpportunityId == id && os.Opportunity.IsActive);
        var totalCount = await query.CountAsync();
        if (totalCount == 0)
        {
            var exists = await db.Opportunities.AsNoTracking().AnyAsync(o => o.Id == id && o.IsActive);
            if (!exists) return Results.Problem(statusCode: 404, title: "Opportunity not found.");
        }

        var rows = await query.Include(os => os.Skill).OrderBy(os => os.Skill.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(os => new OpportunitySkillResponse(os.SkillId, os.Skill.Name, os.IsRequired, os.MinimumLevel.ToString()))
            .ToListAsync();

        return Results.Ok(new PagedResult<OpportunitySkillResponse>(rows, page, pageSize, totalCount));
    }

    private static async Task<IResult> GetSource(int id, AppDbContext db)
    {
        var o = await db.Opportunities.AsNoTracking()
            .Where(o => o.Id == id && o.IsActive)
            .Select(o => new OpportunitySourceResponse(
                o.SourceType.ToString(),
                o.SourceType == OpportunitySourceType.Live && o.Platform != null && o.Platform.IsOfficialIntegrationAvailable,
                o.CollectedAt,
                o.LastUpdatedAt,
                o.DataStatus.ToString()))
            .FirstOrDefaultAsync();

        return o is null ? Results.Problem(statusCode: 404, title: "Opportunity not found.") : Results.Ok(o);
    }

    private static async Task<IResult> GetStats(AppDbContext db)
    {
        var active = db.Opportunities.AsNoTracking().Where(o => o.IsActive);
        var cutoff = DateTime.UtcNow.AddDays(-7);

        var totalActive = await active.CountAsync();
        var publishedLast7Days = await active.CountAsync(o => o.PublishedAt != null && o.PublishedAt >= cutoff);

        var platformCounts = await active
            .GroupBy(o => o.PlatformId)
            .Select(g => new { PlatformId = g.Key, Count = g.Count() })
            .ToListAsync();
        var platformNames = await db.Platforms.AsNoTracking()
            .ToDictionaryAsync(p => p.Id, p => p.DisplayName);
        var byPlatform = platformCounts
            .Select(g => new OpportunityPlatformCount(
                g.PlatformId,
                g.PlatformId is int id && platformNames.TryGetValue(id, out var name) ? name : "Unspecified",
                g.Count))
            .OrderBy(x => x.Name)
            .ToList();

        var categoryCounts = await active
            .GroupBy(o => o.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToListAsync();
        var categoryNames = await db.Categories.AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => c.Name);
        var byCategory = categoryCounts
            .Select(g => new OpportunityCategoryCount(
                g.CategoryId,
                g.CategoryId is int id && categoryNames.TryGetValue(id, out var name) ? name : "Unspecified",
                g.Count))
            .OrderBy(x => x.Name)
            .ToList();

        return Results.Ok(new OpportunityStats(totalActive, publishedLast7Days, byPlatform, byCategory));
    }
}
