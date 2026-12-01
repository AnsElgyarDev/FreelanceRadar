namespace FreelanceRadar.Models;

public enum AssistantMessageRole
{
    User,
    Assistant
}

public class AssistantMessage : IAuditable
{
    public int Id { get; set; }
    public int ConversationId { get; set; }
    public AssistantConversation Conversation { get; set; } = null!;
    public AssistantMessageRole Role { get; set; }
    public string Content { get; set; } = string.Empty;
    public int? RelatedOpportunityId { get; set; }
    public Opportunity? RelatedOpportunity { get; set; }
    public int? RelatedProposalId { get; set; }
    public Proposal? RelatedProposal { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
