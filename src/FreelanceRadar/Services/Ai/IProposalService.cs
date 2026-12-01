using FreelanceRadar.Dtos;

namespace FreelanceRadar.Services.Ai;

public interface IProposalService
{
    Task<ProposalGenerationResponse?> GenerateAsync(
        Guid userId,
        ProposalGenerateRequest request,
        CancellationToken cancellationToken);

    Task<ProposalResponse?> GetAsync(
        Guid userId,
        int proposalId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ProposalResponse>> GetVersionsAsync(
        Guid userId,
        int proposalId,
        CancellationToken cancellationToken);

    Task<ProposalResponse?> UpdateAsync(
        Guid userId,
        int proposalId,
        UpdateProposalRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ProposalResponse>?> RegenerateAsync(
        Guid userId,
        int proposalId,
        RegenerateProposalRequest request,
        CancellationToken cancellationToken);

    Task<ProposalResponse?> SaveAsync(
        Guid userId,
        int proposalId,
        CancellationToken cancellationToken);
}
