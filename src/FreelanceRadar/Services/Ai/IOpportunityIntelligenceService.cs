using FreelanceRadar.Dtos;

namespace FreelanceRadar.Services.Ai;

public interface IOpportunityIntelligenceService
{
    Task<OpportunityIntelligenceResponse?> GetForUserAsync(
        Guid userId,
        int opportunityId,
        CancellationToken cancellationToken);
}
