using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;

namespace FreelanceRadar.Services.Ai;

public sealed class OpportunityIntelligenceService : IOpportunityIntelligenceService
{
    private readonly AppDbContext _db;
    private readonly IProfessionalContextService _contextService;
    private readonly IAiProvider _provider;

    public OpportunityIntelligenceService(
        AppDbContext db,
        IProfessionalContextService contextService,
        IAiProvider provider)
    {
        _db = db;
        _contextService = contextService;
        _provider = provider;
    }

    public Task<OpportunityIntelligenceResponse?> GetDeterministicForUserAsync(
        Guid userId,
        int opportunityId,
        CancellationToken cancellationToken) =>
        GetAsync(userId, opportunityId, cancellationToken, false);

    public Task<OpportunityIntelligenceResponse?> GetForUserAsync(
        Guid userId,
        int opportunityId,
        CancellationToken cancellationToken) =>
        GetAsync(userId, opportunityId, cancellationToken, true);

    private async Task<OpportunityIntelligenceResponse?> GetAsync(
        Guid userId,
        int opportunityId,
        CancellationToken cancellationToken,
        bool useProvider)
    {
        var opportunity = await _db.Opportunities.AsNoTracking()
            .Include(o => o.Client)
            .Include(o => o.OpportunitySkills)
            .ThenInclude(s => s.Skill)
            .FirstOrDefaultAsync(o => o.Id == opportunityId && o.IsActive, cancellationToken);

        if (opportunity is null)
            return null;

        var professionalContext = await _contextService.GetForUserAsync(userId, cancellationToken);

        var profileInput = professionalContext?.Profile is null
            ? null
            : new OpportunityIntelligenceProfileInput(
                professionalContext.Profile.ExperienceLevel,
                professionalContext.Profile.YearsOfExperience,
                professionalContext.Skills.Select(s => s.Name).ToList(),
                professionalContext.Skills.Select(s => s.Level ?? "Unknown").ToList());

        var input = new OpportunityIntelligenceInput(
            opportunity.Id,
            opportunity.Title,
            opportunity.Description,
            opportunity.BudgetMin,
            opportunity.BudgetMax,
            opportunity.Currency,
            opportunity.ExperienceLevel?.ToString(),
            opportunity.OpportunitySkills
                .Select(s => new OpportunityIntelligenceSkillInput(s.SkillId, s.Skill.Name, s.IsRequired, s.MinimumLevel?.ToString()))
                .ToList(),
            opportunity.Client is null
                ? null
                : new OpportunityIntelligenceClientInput(
                    opportunity.Client.Id,
                    opportunity.Client.DisplayName,
                    opportunity.Client.Rating,
                    opportunity.Client.TotalProjectsPosted,
                    opportunity.Client.TotalProjectsHired,
                    opportunity.Client.HiringRate,
                    opportunity.Client.PaymentVerified,
                    opportunity.Client.TotalReviews),
            profileInput,
            (professionalContext?.Portfolio
                .Select(p => new OpportunityIntelligenceProjectInput(p.Title, p.Role, p.Technologies, p.Description))
                .ToList()) ?? new List<OpportunityIntelligenceProjectInput>(),
            (professionalContext?.Tracks
                .Select(t => new OpportunityIntelligenceTrackInput(t.Name, t.Level))
                .ToList()) ?? new List<OpportunityIntelligenceTrackInput>());

        var calculated = OpportunityIntelligenceCalculator.Calculate(input);

        var summary = calculated.MissingFactors.Count == 0
            ? "The opportunity analysis is complete for every available factor."
            : $"The opportunity analysis is incomplete; missing factors: {string.Join(", ", calculated.MissingFactors)}.";

        var aiStatus = "DeterministicOnly";
        if (useProvider)
        {
            var providerRequest = new AiProviderRequest(
                "Write a short neutral explanation of this opportunity analysis. " +
                "Do not assign a score, invent evidence, or make a winning probability claim. " +
                summary,
                500);

            var providerResult = await _provider.GenerateAsync(providerRequest, cancellationToken);
            if (providerResult.IsSuccess && !string.IsNullOrWhiteSpace(providerResult.Content))
            {
                summary = providerResult.Content;
                aiStatus = "Generated";
            }
            else if (providerResult.Failure is { } failure)
            {
                aiStatus = failure.ToString();
            }
        }

        return new OpportunityIntelligenceResponse(
            opportunity.Id,
            calculated.Score,
            calculated.Rating,
            calculated.IsComplete,
            calculated.CoveragePercentage,
            calculated.Factors,
            calculated.MissingFactors,
            summary,
            aiStatus,
            DateTime.UtcNow);
    }
}
