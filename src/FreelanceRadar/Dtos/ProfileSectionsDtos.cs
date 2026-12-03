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

public record CvAnalysisResponse(int CvFileId, string Status, string? ErrorMessage, ExtractedProfileData? Data, DateTime? CompletedAt, DateTime? ConfirmedAt);

public record ExtractedTrack(int TrackId, string? Level);
public record ExtractedSkill(int SkillId, string? Level, decimal? YearsOfExperience);
public record ExtractedExperience(string? Title, string? Company, DateOnly? StartDate, DateOnly? EndDate, string? Description);
public record ExtractedEducation(string? Institution, string? Degree, string? FieldOfStudy, DateOnly? StartDate, DateOnly? GraduationDate);
public record ExtractedCertification(string? CertificateName, string? IssuingOrganization, DateOnly? IssueDate);

public record ExtractedProfileData(
    string? ProfessionalSummary,
    List<ExtractedTrack>? Tracks,
    List<ExtractedSkill>? Skills,
    List<ExtractedExperience>? Experiences,
    List<ExtractedEducation>? Educations,
    List<ExtractedCertification>? Certifications);

public record ConfirmCvRequest(ExtractedProfileData? Data);

public record VerifyEmailRequest(string? Token);
public record ResendVerificationRequest(string? Email);
public record ForgotPasswordRequest(string? Email);
public record ResetPasswordRequest(string? Token, string? NewPassword);
public record RefreshRequest(string? RefreshToken);
public record LogoutRequest(string? RefreshToken);
