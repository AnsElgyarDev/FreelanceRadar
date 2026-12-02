using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;
using FreelanceRadar.Services;

namespace FreelanceRadar.Endpoints;

public static class DashboardEndpoints
{
    private const int StrongMatchThreshold = 80;

    public static IEndpointRouteBuilder MapDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/dashboard")
            .WithTags("Dashboard")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/", GetSummary);

        return app;
    }

    private static async Task<IResult> GetSummary(
        ClaimsPrincipal principal,
        AppDbContext db,
        int recommendationsLimit = 5)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();

        if (recommendationsLimit is < 1 or > 20)
            return FieldErrors.Single("recommendationsLimit", "recommendationsLimit must be between 1 and 20.");

        var profile = await db.FreelancerProfiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId);
        var profilePhotoUrl = await db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.ProfilePhotoUrl)
            .FirstOrDefaultAsync();
        var (firstName, lastName) = SplitName(profile?.FullName);

        var skillCount = await db.UserSkills.CountAsync(s => s.UserId == userId);
        var hasCv = await db.CvFiles.AnyAsync(cv => cv.UserId == userId);
        var experienceCount = await db.Experiences.CountAsync(e => e.UserId == userId);
        var portfolioCount = await db.Portfolios.CountAsync(p => p.UserId == userId);
        var educationCount = await db.Educations.CountAsync(e => e.UserId == userId);
        var certificationCount = await db.Certifications.CountAsync(c => c.UserId == userId);
        var completion = profile is null
            ? 0
            : ProfileCompletion.Calculate(
                profile,
                skillCount,
                hasCv,
                experienceCount,
                portfolioCount,
                educationCount,
                certificationCount).Percentage;

        var cutoff = DateTime.UtcNow.AddDays(-7);
        var newOpportunitiesCount = await db.Opportunities.AsNoTracking()
            .CountAsync(o => o.IsActive && o.PublishedAt != null && o.PublishedAt >= cutoff);

        var cachedMatches = db.MatchResults.AsNoTracking()
            .Where(m => m.UserId == userId &&
                        db.Opportunities.Any(o => o.Id == m.OpportunityId && o.IsActive));
        var strongMatchesCount = await cachedMatches.CountAsync(m => m.Score >= StrongMatchThreshold);
        var cachedRecommendations = await cachedMatches
            .OrderByDescending(m => m.Score)
            .ThenBy(m => m.OpportunityId)
            .Take(recommendationsLimit)
            .Select(m => new { m.OpportunityId, m.Score })
            .ToListAsync();

        var opportunityIds = cachedRecommendations.Select(m => m.OpportunityId).ToList();
        var opportunities = await db.Opportunities.AsNoTracking()
            .Where(o => opportunityIds.Contains(o.Id) && o.IsActive)
            .Include(o => o.Platform)
            .Include(o => o.Category)
            .ToDictionaryAsync(o => o.Id);
        var recommendedOpportunities = cachedRecommendations
            .Where(m => opportunities.ContainsKey(m.OpportunityId))
            .Select(m =>
            {
                var opportunity = opportunities[m.OpportunityId];
                return new DashboardRecommendedOpportunity(
                    opportunity.Id,
                    opportunity.Title,
                    opportunity.Platform?.DisplayName,
                    opportunity.Category?.Name,
                    opportunity.BudgetType.ToString(),
                    opportunity.BudgetMin,
                    opportunity.BudgetMax,
                    opportunity.Currency,
                    m.Score,
                    opportunity.PublishedAt);
            })
            .ToList();

        var savedOpportunitiesCount = await db.SavedOpportunities.AsNoTracking()
            .CountAsync(s => s.UserId == userId);

        var applicationCounts = await db.Applications.AsNoTracking()
            .Where(a => a.UserId == userId)
            .GroupBy(_ => 1)
            .Select(group => new ApplicationStats(
                group.Count(),
                group.Count(a => a.Status == ApplicationStatus.Accepted),
                group.Count(a => a.Status == ApplicationStatus.UnderReview),
                group.Count(a => a.Status == ApplicationStatus.Rejected)))
            .FirstOrDefaultAsync() ?? new ApplicationStats(0, 0, 0, 0);

        var preference = await db.UserPreferences.AsNoTracking()
            .Where(p => p.UserId == userId)
            .FirstOrDefaultAsync() ?? new UserPreference();

        return Results.Ok(new DashboardResponse(
            new DashboardUser(firstName, lastName, profilePhotoUrl, completion),
            new DashboardInsights(newOpportunitiesCount, strongMatchesCount),
            recommendedOpportunities,
            savedOpportunitiesCount,
            applicationCounts,
            ToPreferenceResponse(preference)));
    }

    private static UserPreferenceResponse ToPreferenceResponse(UserPreference preference) => new(
        preference.Language.ToString(),
        preference.Theme.ToString(),
        preference.PreferredBudgetType.ToString(),
        preference.NewMatchingOpportunities,
        preference.StrongMatches,
        preference.ApplicationStatusUpdates,
        preference.NewInvitations,
        preference.ImportantPlatformUpdates,
        preference.Reminders,
        preference.UpdatedAt);

    private static (string? FirstName, string? LastName) SplitName(string? fullName)
    {
        var parts = fullName?.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts is { Length: > 0 }
            ? (parts[0], parts.Length > 1 ? string.Join(' ', parts.Skip(1)) : null)
            : (null, null);
    }
}
