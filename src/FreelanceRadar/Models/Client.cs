namespace FreelanceRadar.Models;

public class Client : IAuditable
{
    public int Id { get; set; }
    public int? PlatformId { get; set; }
    public Platform? Platform { get; set; }
    public string? ExternalClientId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? ProfileUrl { get; set; }
    public decimal? Rating { get; set; }
    public int? TotalProjectsPosted { get; set; }
    public int? TotalProjectsHired { get; set; }
    public decimal? HiringRate { get; set; }
    public bool? PaymentVerified { get; set; }
    public int? TotalReviews { get; set; }
    public string? Currency { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Opportunity> Opportunities { get; set; } = new List<Opportunity>();
}
