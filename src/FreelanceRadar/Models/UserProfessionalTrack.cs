namespace FreelanceRadar.Models;

public class UserProfessionalTrack
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public int ProfessionalTrackId { get; set; }
    public ProfessionalTrack ProfessionalTrack { get; set; } = null!;

    public ExperienceLevel Level { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}