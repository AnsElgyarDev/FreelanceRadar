using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;
using FreelanceRadar.Services;

namespace FreelanceRadar.Endpoints;

public static class MatchingEndpoints
{
    public static IEndpointRouteBuilder MapMatchingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/matching")
            .WithTags("Matching")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/", GetAll);
        group.MapPost("/refresh", Refresh);
        group.MapGet("/{opportunityId:int}", GetAnalysis);

        return app;
    }

    private static async Task<IResult> GetAll(
        ClaimsPrincipal principal,
        AppDbContext db,
        int page = 1,
        int pageSize = 20)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();

        var v = new FieldErrors();
        if (page < 1) v.Add("page", "page must be at least 1.");
        if (pageSize is < 1 or > 100) v.Add("pageSize", "pageSize must be between 1 and 100.");
        if (pageSize is >= 1 and <= 100 && page > int.MaxValue / pageSize)
            v.Add("page", "page is too large.");
        if (v.HasErrors) return v.ToResult();

        var opportunities = await LoadOpportunitiesAsync(db);
        var results = await db.MatchResults
            .Where(m => m.UserId == userId)
            .ToDictionaryAsync(m => m.OpportunityId);

        if (opportunities.Any(o => !results.ContainsKey(o.Id)))
        {
            var userProfile = await LoadUserProfileAsync(db, userId);
            foreach (var opportunity in opportunities.Where(o => !results.ContainsKey(o.Id)))
            {
                var calculatedAt = DateTime.UtcNow;
                var analysis = MatchingCalculator.Calculate(opportunity, userProfile);
                var result = new MatchResult
                {
                    UserId = userId,
                    OpportunityId = opportunity.Id,
                    Score = analysis.Score,
                    AnalysisJson = JsonSerializer.Serialize(analysis),
                    CalculatedAt = calculatedAt
                };
                db.MatchResults.Add(result);
                results.Add(opportunity.Id, result);
            }

            await db.SaveChangesAsync();
        }

        var items = opportunities
            .Select(o => ToResponse(results[o.Id], o))
            .OrderByDescending(m => m.Score)
            .ThenBy(m => m.Opportunity.Id)
            .ToList();

        return Results.Ok(new PagedResult<MatchAnalysisResponse>(
            items.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            page,
            pageSize,
            items.Count));
    }

    private static async Task<IResult> GetAnalysis(
        int opportunityId,
        ClaimsPrincipal principal,
        AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
        if (opportunityId <= 0) return FieldErrors.Single("opportunityId", "opportunityId must be positive.");

        var opportunity = await LoadOpportunityAsync(db, opportunityId);
        if (opportunity is null)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Opportunity not found.");

        var result = await db.MatchResults
            .FirstOrDefaultAsync(m => m.UserId == userId && m.OpportunityId == opportunityId);
        if (result is null)
        {
            var userProfile = await LoadUserProfileAsync(db, userId);
            result = CalculateResult(userId, opportunity, userProfile);
            db.MatchResults.Add(result);
            await db.SaveChangesAsync();
        }

        return Results.Ok(ToResponse(result, opportunity));
    }

    private static async Task<IResult> Refresh(ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();

        var opportunities = await LoadOpportunitiesAsync(db);
        var userProfile = await LoadUserProfileAsync(db, userId);
        var results = await db.MatchResults.Where(m => m.UserId == userId).ToListAsync();
        var resultsByOpportunity = results.ToDictionary(m => m.OpportunityId);
        var activeIds = opportunities.Select(o => o.Id).ToHashSet();
        db.MatchResults.RemoveRange(results.Where(m => !activeIds.Contains(m.OpportunityId)));

        var refreshedAt = DateTime.UtcNow;
        foreach (var opportunity in opportunities)
        {
            var analysis = MatchingCalculator.Calculate(opportunity, userProfile);
            var result = resultsByOpportunity.TryGetValue(opportunity.Id, out var existing)
                ? existing
                : new MatchResult { UserId = userId, OpportunityId = opportunity.Id };
            result.Score = analysis.Score;
            result.AnalysisJson = JsonSerializer.Serialize(analysis);
            result.CalculatedAt = refreshedAt;
            if (existing is null) db.MatchResults.Add(result);
        }

        await db.SaveChangesAsync();
        return Results.Ok(new RefreshMatchingResponse(opportunities.Count, refreshedAt));
    }

    private static MatchResult CalculateResult(
        Guid userId,
        Opportunity opportunity,
        MatchingUserProfile userProfile)
    {
        var analysis = MatchingCalculator.Calculate(opportunity, userProfile);
        return new MatchResult
        {
            UserId = userId,
            OpportunityId = opportunity.Id,
            Score = analysis.Score,
            AnalysisJson = JsonSerializer.Serialize(analysis),
            CalculatedAt = DateTime.UtcNow
        };
    }

    private static async Task<List<Opportunity>> LoadOpportunitiesAsync(AppDbContext db) =>
        await db.Opportunities.AsNoTracking()
            .Where(o => o.IsActive)
            .Include(o => o.Platform)
            .Include(o => o.Category)
            .Include(o => o.Client)
            .Include(o => o.OpportunitySkills)
                .ThenInclude(s => s.Skill)
            .OrderBy(o => o.Id)
            .ToListAsync();

    private static async Task<Opportunity?> LoadOpportunityAsync(AppDbContext db, int opportunityId) =>
        await db.Opportunities.AsNoTracking()
            .Where(o => o.Id == opportunityId && o.IsActive)
            .Include(o => o.Platform)
            .Include(o => o.Category)
            .Include(o => o.Client)
            .Include(o => o.OpportunitySkills)
                .ThenInclude(s => s.Skill)
            .FirstOrDefaultAsync();

    private static async Task<MatchingUserProfile> LoadUserProfileAsync(AppDbContext db, Guid userId)
    {
        var profile = await db.FreelancerProfiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId);
        var skills = await db.UserSkills.AsNoTracking()
            .Where(s => s.UserId == userId)
            .ToDictionaryAsync(s => s.SkillId);
        var categoryIds = await db.UserCategories.AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => c.CategoryId)
            .ToHashSetAsync();
        var preferenceBudgetType = await db.UserPreferences.AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => (PreferredBudgetType?)p.PreferredBudgetType)
            .FirstOrDefaultAsync();

        var budgetType = preferenceBudgetType is not null and not PreferredBudgetType.Any
            ? preferenceBudgetType
            : profile?.PreferredBudgetType is not null and not PreferredBudgetType.Any
                ? profile.PreferredBudgetType
                : null;

        return new MatchingUserProfile(profile, skills, categoryIds, budgetType);
    }

    private static MatchAnalysisResponse ToResponse(MatchResult result, Opportunity opportunity)
    {
        var analysis = JsonSerializer.Deserialize<MatchingAnalysisData>(result.AnalysisJson)
            ?? throw new InvalidOperationException("The stored match analysis is invalid.");

        return new MatchAnalysisResponse(
            ToSummary(opportunity),
            result.Score,
            analysis.SkillsMatchScore,
            analysis.ExperienceMatchScore,
            analysis.CategoryMatchScore,
            analysis.BudgetMatchScore,
            analysis.RelevantSkills,
            analysis.MissingSkills,
            analysis.Reasons,
            analysis.Explanation,
            result.CalculatedAt);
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
}
