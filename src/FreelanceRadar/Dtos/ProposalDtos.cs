namespace FreelanceRadar.Dtos;

public record ProposalGenerateRequest(
    int? OpportunityId,
    int? GenerationId,
    Dictionary<string, string>? Answers,
    bool? ApproveAnswers,
    string? AdditionalInstructions);

public record ProposalQuestion(string Question, string Key);

public record ProposalGenerationResponse(
    int GenerationId,
    string Status,
    List<ProposalQuestion> Questions,
    Dictionary<string, string>? PendingAnswers,
    List<ProposalResponse> Proposals);

public record ProposalResponse(
    int Id,
    int? OpportunityId,
    int GenerationId,
    string Style,
    string Content,
    int Version,
    bool IsEdited,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record UpdateProposalRequest(string? Content);

public record RegenerateProposalRequest(string? AdditionalInstructions);

public record SaveProposalRequest;

public record ProposalProviderOutput(
    string Mode,
    List<ProposalQuestion> Questions,
    Dictionary<string, string> Proposals);
