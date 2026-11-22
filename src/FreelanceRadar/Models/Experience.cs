namespace FreelanceRadar.Models;

// Structured work history. The AI may only use real experience stored here (never invent it).
public class Experience
{
    public int Id { get; set; }

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string? Company { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }   // null = current position
    public string? Description { get; set; }
}
