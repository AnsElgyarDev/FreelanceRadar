namespace FreelanceRadar.Models;

// Project categories / specializations. Seeded, never deleted.
public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public ICollection<UserCategory> UserCategories { get; set; } = new List<UserCategory>();
    public ICollection<SkillCategory> SkillCategories { get; set; } = new List<SkillCategory>();
}
