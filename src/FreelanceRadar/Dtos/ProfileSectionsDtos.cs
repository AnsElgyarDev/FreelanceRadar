using System.Text.Json;

namespace FreelanceRadar.Dtos;

public record EducationRequest(string? Institution, string? Degree, string? FieldOfStudy, DateOnly? StartDate, DateOnly? GraduationDate, string? Description);

public record EducationResponse(int Id, string Institution, string Degree, string? FieldOfStudy, DateOnly? StartDate, DateOnly? GraduationDate, string? Description, DateTime CreatedAt, DateTime UpdatedAt);

public record CertificationRequest(string? CertificateName, string? IssuingOrganization, DateOnly? IssueDate, DateOnly? ExpiryDate, string? CredentialId, string? CredentialUrl);

public record CertificationResponse(int Id, string CertificateName, string? IssuingOrganization, DateOnly? IssueDate, DateOnly? ExpiryDate, string? CredentialId, string? CredentialUrl, DateTime CreatedAt, DateTime UpdatedAt);

public record LanguageRequest(string? Language, string? ProficiencyLevel);

public record LanguageResponse(int Id, string Language, string ProficiencyLevel);

public record ProfessionalTrackResponse(int Id, string Name, string Slug);

public record AddTrackRequest(int TrackId, string? ExperienceLevel);

public record UpdateTrackRequest(string? ExperienceLevel);

public record UserTrackResponse(int TrackId, string Name, string Slug, string ExperienceLevel);

public record CvFileResponse(int Id, string OriginalFileName, string ContentType, long SizeBytes, DateTime CreatedAt);

public record CvAnalysisResponse(string Status, ExtractedProfileData? ExtractedData, string? ErrorMessage, DateTime? CompletedAt, DateTime? ConfirmedAt);

public record ExtractedProfileData(
    string? Summary,
    List<JsonElement>? Tracks,
    List<JsonElement>? Skills,
    List<JsonElement>? Experiences,
    List<JsonElement>? Education,
    List<JsonElement>? Certifications,
    List<JsonElement>? Projects);

public record ConfirmCvRequest(ExtractedProfileData? Data);

public record VerifyEmailRequest(string? Token);
public record ResendVerificationRequest(string? Email);
public record ForgotPasswordRequest(string? Email);
public record ResetPasswordRequest(string? Token, string? NewPassword);
public record RefreshRequest(string? RefreshToken);
public record LogoutRequest(string? RefreshToken);
