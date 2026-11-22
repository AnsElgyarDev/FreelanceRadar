namespace FreelanceRadar.Models;

// Join table: which categories a skill belongs to (many-to-many).
public class SkillCategory
{
    public int SkillId { get; set; }
    public Skill Skill { get; set; } = null!;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
}
