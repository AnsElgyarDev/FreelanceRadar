namespace FreelanceRadar.Models;

public class OpportunitySkill
{
    public int OpportunityId { get; set; }
    public Opportunity Opportunity { get; set; } = null!;
    public int SkillId { get; set; }
    public Skill Skill { get; set; } = null!;
    public bool IsRequired { get; set; } = true;
    public SkillLevel? MinimumLevel { get; set; }
}
