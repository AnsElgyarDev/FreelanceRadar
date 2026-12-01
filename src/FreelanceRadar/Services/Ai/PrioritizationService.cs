using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Models;

namespace FreelanceRadar.Services.Ai;

public sealed class PrioritizationService : IPrioritizationService
{
    private readonly AppDbContext _db;
    private readonly IOpportunityIntelligenceService _intelligence;

    public PrioritizationService(AppDbContext db, IOpportunityIntelligenceService intelligence)
    {
        _db = db;
        _intelligence = intelligence;
    }

    public async Task<PagedResult<PrioritizedOpportunityResponse>> GetRankedAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var all = await GetAllRankedAsync(userId, cancellationToken);
        var totalCount = all.Count;
        var items = all
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedResult<PrioritizedOpportunityResponse>(items, page, pageSize, totalCount);
    }

    public async Task<PriorityExplanationResponse?> GetPriorityAsync(
        Guid userId,
        int opportunityId,
        CancellationToken cancellationToken)
    {
        var all = await GetAllRankedAsync(userId, cancellationToken);
        return all
            .Where(x => x.Opportunity.Id == opportunityId)
            .Select(x => new PriorityExplanationResponse(
                x.Opportunity.Id,
                x.Rank,
                x.PriorityScore,
                x.PriorityLabel,
                x.EligibilityStatus,
                x.ApplicationLimitStatus,
                x.CoveragePercentage,
                x.RecommendationReasons,
                x.MissingInformation,
                Array.Empty<PrioritizationFactor>().ToList()))
            .FirstOrDefault();
    }

    private async Task<List<PrioritizedOpportunityResponse>> GetAllRankedAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var opportunities = await _db.Opportunities.AsNoTracking()
            .Include(o => o.Platform)
            .Include(o => o.Category)
            .Include(o => o.Client)
            .Include(o => o.OpportunitySkills).ThenInclude(os => os.Skill)
            .Where(o => o.IsActive)
            .OrderBy(o => o.Id)
            .ToListAsync(cancellationToken);

        var matchScores = await _db.MatchResults.AsNoTracking()
            .Where(m => m.UserId == userId)
            .ToDictionaryAsync(m => m.OpportunityId, m => m.Score, cancellationToken);

        var connections = await _db.UserPlatformConnections.AsNoTracking()
            .Where(c => c.UserId == userId)
            .Include(c => c.Platform)
            .ToDictionaryAsync(c => c.PlatformId, cancellationToken);

        var rows = new List<PrioritizedOpportunityResponse>();
        foreach (var opportunity in opportunities)
        {
            matchScores.TryGetValue(opportunity.Id, out var matchScore);
            var intelligence = await _intelligence.GetDeterministicForUserAsync(
                userId,
                opportunity.Id,
                cancellationToken);

            int? opportunityScore = intelligence?.Score;
            var coverage = intelligence?.CoveragePercentage ?? 0;

            var clientHistory = intelligence?.Factors
                .FirstOrDefault(f => f.Name == "ClientHiringRate") is { IsAvailable: true, Score: not null } hiring
                    ? hiring.Score
                    : null;
            var budgetFairness = intelligence?.Factors
                .FirstOrDefault(f => f.Name == "BudgetFairness") is { IsAvailable: true, Score: not null } budget
                    ? budget.Score
                    : null;
            var projectClarity = intelligence?.Factors
                .FirstOrDefault(f => f.Name == "ProjectClarity") is { IsAvailable: true, Score: not null } clarity
                    ? clarity.Score
                    : null;

            var eligibility = GetEligibility(opportunity, connections);
            var input = new PrioritizationInput(
                opportunity.Id,
                matchScores.ContainsKey(opportunity.Id) ? matchScore : null,
                opportunityScore,
                coverage,
                clientHistory,
                budgetFairness,
                projectClarity,
                eligibility,
                "NotVerified");

            var calculated = PrioritizationCalculator.Calculate(input);
            rows.Add(new PrioritizedOpportunityResponse(
                ToSummary(opportunity),
                0,
                calculated.PriorityScore,
                calculated.PriorityLabel,
                input.MatchScore,
                input.OpportunityScore,
                input.OpportunityCoverage,
                clientHistory,
                budgetFairness,
                projectClarity,
                eligibility,
                "NotVerified",
                calculated.CoveragePercentage,
                calculated.RecommendationReasons.ToList(),
                calculated.MissingInformation.ToList()));
        }

        return rows
            .OrderByDescending(r => r.PriorityScore)
            .ThenBy(r => r.Opportunity.Id)
            .Select((r, index) => r with { Rank = index + 1 })
            .ToList();
    }

    private static string GetEligibility(
        Opportunity opportunity,
        IReadOnlyDictionary<int, UserPlatformConnection> connections)
    {
        if (opportunity.PlatformId is not { } platformId)
            return "Unknown";

        if (!connections.TryGetValue(platformId, out var connection))
            return "Unknown";

        if (connection.Platform is not { IsEnabled: true })
            return "Ineligible";

        return connection.ConnectionStatus switch
        {
            PlatformConnectionStatus.Connected => "Eligible",
            PlatformConnectionStatus.ConnectionExpired or
            PlatformConnectionStatus.ConnectionError or
            PlatformConnectionStatus.LimitedAccess => "Ineligible",
            _ => "Unknown"
        };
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
