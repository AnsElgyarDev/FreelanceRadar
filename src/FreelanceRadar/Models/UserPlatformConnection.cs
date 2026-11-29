namespace FreelanceRadar.Models;

public class UserPlatformConnection : IAuditable
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public int PlatformId { get; set; }
    public Platform Platform { get; set; } = null!;
    public PlatformConnectionMethod ConnectionMethod { get; set; } = PlatformConnectionMethod.ManualPlatformLink;
    public PlatformConnectionStatus ConnectionStatus { get; set; } = PlatformConnectionStatus.NotConnected;
    public string? ExternalAccountReference { get; set; }
    public DateTime? LastSyncAt { get; set; }
    public string? LastError { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
