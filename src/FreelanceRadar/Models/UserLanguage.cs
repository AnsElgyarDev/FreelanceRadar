namespace FreelanceRadar.Models;

public class UserLanguage
{
    public int Id { get; set; }

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string Language { get; set; } = string.Empty;
    public LanguageProficiency ProficiencyLevel { get; set; }
}