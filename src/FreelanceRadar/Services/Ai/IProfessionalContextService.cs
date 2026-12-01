namespace FreelanceRadar.Services.Ai;

public interface IProfessionalContextService
{
    Task<ProfessionalContext?> GetForUserAsync(
        Guid userId,
        CancellationToken cancellationToken);
}
