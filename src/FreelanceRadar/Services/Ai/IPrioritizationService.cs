using FreelanceRadar.Dtos;

namespace FreelanceRadar.Services.Ai;

public interface IPrioritizationService
{
    Task<PagedResult<PrioritizedOpportunityResponse>> GetRankedAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<PriorityExplanationResponse?> GetPriorityAsync(
        Guid userId,
        int opportunityId,
        CancellationToken cancellationToken);
}
