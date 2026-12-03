namespace FreelanceRadar.Models;

public class Portfolio : IAuditable
{
    public int Id { get; set; }

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string ProjectName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Role { get; set; }
    public string? Technologies { get; set; }
    public string? ProjectUrl { get; set; }
    public string? ImageUrl { get; set; }
    public DateOnly? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}