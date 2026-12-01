namespace FreelanceRadar.Models;

public enum ProposalStyle
{
    ShortDirect,
    CreativePersuasive,
    DetailedProfessional
}

public enum ProposalStatus
{
    Draft,
    Saved,
    Superseded
}

public class Proposal : IAuditable
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public int? OpportunityId { get; set; }
    public Opportunity? Opportunity { get; set; }
    public int GenerationId { get; set; }
    public ProposalGeneration Generation { get; set; } = null!;
    public ProposalStyle Style { get; set; }
    public string Content { get; set; } = string.Empty;
    public int Version { get; set; }
    public bool IsEdited { get; set; }
    public ProposalStatus Status { get; set; } = ProposalStatus.Draft;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
