namespace FreelanceRadar.Models;

// Join table: a user's preferred categories.
public class UserCategory
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
}
