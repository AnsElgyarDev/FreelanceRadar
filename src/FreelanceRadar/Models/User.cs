namespace FreelanceRadar.Models;

public class User : IAuditable
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "User";
    public bool IsEmailVerified { get; set; } = false;
    public AccountStatus AccountStatus { get; set; } = AccountStatus.Active;
    public string? ProfilePhotoUrl { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public FreelancerProfile? Profile { get; set; }
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<EmailVerificationToken> EmailVerificationTokens { get; set; } = new List<EmailVerificationToken>();
    public ICollection<PasswordResetToken> PasswordResetTokens { get; set; } = new List<PasswordResetToken>();
    public ICollection<UserSkill> UserSkills { get; set; } = new List<UserSkill>();
    public ICollection<UserCategory> UserCategories { get; set; } = new List<UserCategory>();
    public ICollection<Experience> Experiences { get; set; } = new List<Experience>();
    public ICollection<Portfolio> Portfolios { get; set; } = new List<Portfolio>();
    public ICollection<Education> Educations { get; set; } = new List<Education>();
    public ICollection<Certification> Certifications { get; set; } = new List<Certification>();
    public ICollection<UserLanguage> UserLanguages { get; set; } = new List<UserLanguage>();
    public ICollection<UserProfessionalTrack> UserProfessionalTracks { get; set; } = new List<UserProfessionalTrack>();
    public ICollection<CvFile> CvFiles { get; set; } = new List<CvFile>();
    public ICollection<UserPlatformConnection> PlatformConnections { get; set; } = new List<UserPlatformConnection>();
    public ICollection<SavedOpportunity> SavedOpportunities { get; set; } = new List<SavedOpportunity>();
    public ICollection<Application> Applications { get; set; } = new List<Application>();
    public UserPreference? Preferences { get; set; }
}