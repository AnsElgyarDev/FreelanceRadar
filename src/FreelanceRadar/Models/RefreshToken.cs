namespace FreelanceRadar.Models;

public class RefreshToken
{
    public int Id { get; set; }

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    // SHA-256 hash of the token. The raw token is never stored (same idea as passwords).
    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedByIp { get; set; }
    public DateTime? RevokedAt { get; set; }

    // Token rotation: when this token is used, it is revoked and replaced by a new one.
    public int? ReplacedByTokenId { get; set; }
    public RefreshToken? ReplacedByToken { get; set; }

    // Read-only helper, not mapped to a column.
    public bool IsActive => RevokedAt is null && ExpiresAt > DateTime.UtcNow;
}
