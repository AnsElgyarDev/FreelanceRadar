namespace FreelanceRadar.Dtos;

public record CreateApplicationRequest(
    int OpportunityId,
    DateTime? ApplicationDate,
    string? SubmittedProposal,
    string? Status,
    string? Notes);

public record CreateManualApplicationRequest(
    int PlatformId,
    int? OpportunityId,
    string? ProjectTitle,
    string? ProjectDescription,
    string? ProjectUrl,
    DateTime? ApplicationDate,
    decimal? BudgetMin,
    decimal? BudgetMax,
    string? Currency,
    string? BudgetType,
    string? SubmittedProposal,
    string? Status,
    string? Notes);

public record UpdateApplicationStatusRequest(string? Status);

public record UpdateApplicationNotesRequest(string? Notes);

public record ApplicationResponse(
    int Id,
    int? OpportunityId,
    int? PlatformId,
    string? PlatformName,
    string ProjectTitle,
    string? ProjectDescription,
    string? ProjectUrl,
    decimal? BudgetMin,
    decimal? BudgetMax,
    string? Currency,
    string? BudgetType,
    DateTime ApplicationDate,
    string? SubmittedProposal,
    string Status,
    string SourceType,
    string StatusSource,
    DateTime LastStatusUpdateAt,
    string? Notes,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record ApplicationStats(int TotalApplied, int Accepted, int UnderReview, int Rejected);
