namespace FreelanceRadar.Models;

public class Platform
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public string? Description { get; set; }
    public PlatformIntegrationStatus IntegrationStatus { get; set; } = PlatformIntegrationStatus.Unsupported;
    public bool IsEnabled { get; set; } = true;
    public bool IsOfficialIntegrationAvailable { get; set; }

    public ICollection<UserPlatformConnection> UserConnections { get; set; } = new List<UserPlatformConnection>();
}
