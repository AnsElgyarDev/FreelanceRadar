namespace FreelanceRadar.Models;

public class Skill
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;  
    public bool IsActive { get; set; } = true;

    public ICollection<UserSkill> UserSkills { get; set; } = new List<UserSkill>();
    public ICollection<SkillCategory> SkillCategories { get; set; } = new List<SkillCategory>();
}
