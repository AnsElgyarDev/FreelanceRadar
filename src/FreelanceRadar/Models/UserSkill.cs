namespace FreelanceRadar.Models;

// Join table: the skills a user has.
public class UserSkill
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public int SkillId { get; set; }
    public Skill Skill { get; set; } = null!;

    public SkillLevel? Level { get; set; }
    public decimal? YearsOfExperience { get; set; }
}
