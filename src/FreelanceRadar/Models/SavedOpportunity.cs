namespace FreelanceRadar.Models;

public class SavedOpportunity
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public int OpportunityId { get; set; }
    public Opportunity Opportunity { get; set; } = null!;
    public DateTime SavedAt { get; set; } = DateTime.UtcNow;
}
