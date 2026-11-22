namespace FreelanceRadar.Models;

// Entities that keep creation/update timestamps (UTC). AppDbContext stamps UpdatedAt on every update.
public interface IAuditable
{
    DateTime CreatedAt { get; set; }
    DateTime UpdatedAt { get; set; }
}
