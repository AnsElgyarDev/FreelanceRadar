namespace FreelanceRadar.Models;

public class ProfessionalTrack
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;

    public ICollection<UserProfessionalTrack> UserProfessionalTracks { get; set; } = new List<UserProfessionalTrack>();
}