namespace FreelanceRadar.Dtos;

public record PlatformResponse(
    int Id,
    string Name,
    string DisplayName,
    string Slug,
    string? LogoUrl,
    string? Description,
    string IntegrationStatus,
    bool IsEnabled,
    bool IsOfficialIntegrationAvailable);

public record PlatformConnectionResponse(
    int Id,
    int PlatformId,
    string PlatformName,
    string PlatformDisplayName,
    string PlatformSlug,
    string ConnectionMethod,
    string ConnectionStatus,
    string? ExternalAccountReference,
    DateTime? LastSyncAt,
    string? LastError,
    DateTime CreatedAt,
    DateTime UpdatedAt);
