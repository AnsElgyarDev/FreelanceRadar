namespace FreelanceRadar.Dtos;

public record SaveOpportunityRequest(int OpportunityId);

public record SavedOpportunityResponse(int Id, DateTime SavedAt, OpportunitySummary Opportunity);

public record SavedOpportunityStatusResponse(int OpportunityId, bool IsSaved, DateTime? SavedAt, bool IsActive);
