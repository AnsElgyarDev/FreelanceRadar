namespace FreelanceRadar.Models;

// Fixed list of skills. Seeded, never deleted (use IsActive to hide one).
public class Skill
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;   // lowercase, unique
    public bool IsActive { get; set; } = true;

    public ICollection<UserSkill> UserSkills { get; set; } = new List<UserSkill>();
}
