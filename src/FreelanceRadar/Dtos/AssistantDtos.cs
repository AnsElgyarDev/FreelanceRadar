namespace FreelanceRadar.Dtos;

public record CreateAssistantConversationRequest(string? Title);

public record AssistantConversationResponse(
    int Id,
    string Title,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record SendAssistantMessageRequest(
    string? Content,
    int? OpportunityId,
    int? ProposalId);

public record AssistantMessageResponse(
    int Id,
    int ConversationId,
    string Role,
    string Content,
    int? RelatedOpportunityId,
    int? RelatedProposalId,
    DateTime CreatedAt);
