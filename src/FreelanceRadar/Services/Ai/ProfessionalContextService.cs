using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;

namespace FreelanceRadar.Services.Ai;

public sealed class ProfessionalContextService : IProfessionalContextService
{
    private const int MaxTracks = 10;
    private const int MaxSkills = 50;
    private const int MaxExperience = 10;
    private const int MaxPortfolio = 10;
    private const int MaxEducation = 10;
    private const int MaxCertifications = 10;
    private const int MaxLanguages = 10;
    private const int MaxContextCharacters = 20_000;
    private const int MaxTextCharacters = 1_000;

    private readonly AppDbContext _db;

    public ProfessionalContextService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ProfessionalContext?> GetForUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var profile = await _db.FreelancerProfiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        var tracks = await _db.UserProfessionalTracks.AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.ProfessionalTrack.Name)
            .Take(MaxTracks)
            .Select(t => new ProfessionalTrackContext(t.ProfessionalTrack.Name, t.Level.ToString()))
            .ToListAsync(cancellationToken);

        var skills = await _db.UserSkills.AsNoTracking()
            .Where(s => s.UserId == userId && s.Skill.IsActive)
            .OrderBy(s => s.Skill.Name)
            .Take(MaxSkills)
            .Select(s => new ProfessionalSkillContext(s.Skill.Name, s.Level.HasValue ? s.Level.Value.ToString() : null))
            .ToListAsync(cancellationToken);

        var experienceRows = await _db.Experiences.AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderBy(e => e.EndDate == null ? 0 : 1)
            .ThenByDescending(e => e.StartDate)
            .Take(MaxExperience)
            .ToListAsync(cancellationToken);

        var portfolioRows = await _db.Portfolios.AsNoTracking()
            .Where(p => p.UserId == userId)
            .OrderBy(p => p.CompletedAt == null ? 0 : 1)
            .ThenByDescending(p => p.CompletedAt)
            .ThenByDescending(p => p.Id)
            .Take(MaxPortfolio)
            .ToListAsync(cancellationToken);

        var educationRows = await _db.Educations.AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderBy(e => e.GraduationDate == null ? 0 : 1)
            .ThenByDescending(e => e.GraduationDate)
            .ThenByDescending(e => e.StartDate)
            .Take(MaxEducation)
            .ToListAsync(cancellationToken);

        var certificationRows = await _db.Certifications.AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.ExpiryDate == null ? 0 : 1)
            .ThenByDescending(c => c.ExpiryDate)
            .ThenByDescending(c => c.IssueDate)
            .Take(MaxCertifications)
            .ToListAsync(cancellationToken);

        var languages = await _db.UserLanguages.AsNoTracking()
            .Where(l => l.UserId == userId)
            .OrderBy(l => l.Language)
            .Take(MaxLanguages)
            .Select(l => new ProfessionalLanguageContext(l.Language, l.ProficiencyLevel.ToString()))
            .ToListAsync(cancellationToken);

        var userPreference = await _db.UserPreferences.AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        if (profile is null && tracks.Count == 0 && skills.Count == 0 && experienceRows.Count == 0 &&
            portfolioRows.Count == 0 && educationRows.Count == 0 && certificationRows.Count == 0 && languages.Count == 0 && userPreference is null)
        {
            return null;
        }

        var profileContext = profile is null
            ? null
            : new ProfessionalProfileContext(
                profile.Headline,
                Trim(profile.Bio),
                profile.YearsOfExperience,
                profile.ExperienceLevel?.ToString(),
                profile.Availability?.ToString(),
                profile.PreferredWorkType?.ToString(),
                profile.PreferredBudgetMin,
                profile.PreferredBudgetMax,
                profile.PreferredCurrency,
                profile.PreferredBudgetType.ToString());

        var experience = experienceRows.Select(e => new ProfessionalExperienceContext(
            e.Title,
            e.Company,
            e.StartDate,
            e.EndDate,
            Trim(e.Description))).ToList();

        var portfolio = portfolioRows.Select(p => new ProfessionalPortfolioContext(
            p.ProjectName,
            p.Role,
            p.Technologies,
            Trim(p.Description),
            p.ProjectUrl,
            p.CompletedAt)).ToList();

        var education = educationRows.Select(e => new ProfessionalEducationContext(
            e.Institution,
            e.Degree,
            e.FieldOfStudy,
            e.StartDate,
            e.GraduationDate,
            Trim(e.Description))).ToList();

        var certifications = certificationRows.Select(c => new ProfessionalCertificationContext(
            c.CertificateName,
            c.IssuingOrganization,
            c.IssueDate,
            c.ExpiryDate,
            c.CredentialUrl)).ToList();

        var preferences = profile is null && userPreference is null
            ? Array.Empty<ProfessionalPreferenceContext>()
            : new[]
            {
                new ProfessionalPreferenceContext(
                    (profile?.PreferredBudgetType ?? userPreference?.PreferredBudgetType)?.ToString() ?? "Any",
                    profile?.PreferredWorkType?.ToString(),
                    profile?.PreferredCurrency,
                    profile?.PreferredBudgetMin,
                    profile?.PreferredBudgetMax)
            };

        var wasTruncated =
            await HasMoreAsync(_db.UserProfessionalTracks, userId, tracks.Count, cancellationToken) ||
            await HasMoreAsync(_db.UserSkills, userId, skills.Count, cancellationToken) ||
            await HasMoreAsync(_db.Experiences, userId, experience.Count, cancellationToken) ||
            await HasMoreAsync(_db.Portfolios, userId, portfolio.Count, cancellationToken) ||
            await HasMoreAsync(_db.Educations, userId, education.Count, cancellationToken) ||
            await HasMoreAsync(_db.Certifications, userId, certifications.Count, cancellationToken) ||
            await HasMoreAsync(_db.UserLanguages, userId, languages.Count, cancellationToken);

        var context = new ProfessionalContext(
            profileContext,
            tracks,
            skills,
            experience,
            portfolio,
            education,
            certifications,
            languages,
            preferences,
            Array.Empty<string>(),
            wasTruncated);

        if (EstimateSize(context) > MaxContextCharacters)
            return new ProfessionalContext(
                profileContext,
                tracks,
                skills,
                experience,
                portfolio,
                education,
                certifications,
                languages,
                preferences,
                Array.Empty<string>(),
                true);

        return context;
    }

    private static string? Trim(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : value.Length <= MaxTextCharacters ? value : value[..MaxTextCharacters];

    private static int EstimateSize(ProfessionalContext context)
    {
        var fields = new[]
        {
            context.Profile?.Headline,
            context.Profile?.Bio,
            string.Join("|", context.Tracks.Select(t => t.Name + t.Level)),
            string.Join("|", context.Skills.Select(s => s.Name + s.Level)),
            string.Join("|", context.Experience.Select(e => e.Title + e.Company + e.Description)),
            string.Join("|", context.Portfolio.Select(p => p.Title + p.Role + p.Technologies + p.Description)),
            string.Join("|", context.Education.Select(e => e.Institution + e.Degree + e.FieldOfStudy + e.Description)),
            string.Join("|", context.Certifications.Select(c => c.Name + c.IssuingOrganization)),
            string.Join("|", context.Languages.Select(l => l.Language + l.ProficiencyLevel))
        };

        return fields.Sum(field => field?.Length ?? 0);
    }

    private static async Task<bool> HasMoreAsync<TEntity>(
        DbSet<TEntity> set,
        Guid userId,
        int keptCount,
        CancellationToken cancellationToken) where TEntity : class
    {
        var total = typeof(TEntity) switch
        {
            var t when t == typeof(FreelanceRadar.Models.UserProfessionalTrack) =>
                await set.Cast<FreelanceRadar.Models.UserProfessionalTrack>()
                    .CountAsync(e => e.UserId == userId, cancellationToken),
            var t when t == typeof(FreelanceRadar.Models.UserSkill) =>
                await set.Cast<FreelanceRadar.Models.UserSkill>()
                    .CountAsync(e => e.UserId == userId, cancellationToken),
            var t when t == typeof(FreelanceRadar.Models.Experience) =>
                await set.Cast<FreelanceRadar.Models.Experience>()
                    .CountAsync(e => e.UserId == userId, cancellationToken),
            var t when t == typeof(FreelanceRadar.Models.Portfolio) =>
                await set.Cast<FreelanceRadar.Models.Portfolio>()
                    .CountAsync(e => e.UserId == userId, cancellationToken),
            var t when t == typeof(FreelanceRadar.Models.Education) =>
                await set.Cast<FreelanceRadar.Models.Education>()
                    .CountAsync(e => e.UserId == userId, cancellationToken),
            var t when t == typeof(FreelanceRadar.Models.Certification) =>
                await set.Cast<FreelanceRadar.Models.Certification>()
                    .CountAsync(e => e.UserId == userId, cancellationToken),
            var t when t == typeof(FreelanceRadar.Models.UserLanguage) =>
                await set.Cast<FreelanceRadar.Models.UserLanguage>()
                    .CountAsync(e => e.UserId == userId, cancellationToken),
            _ => 0
        };

        return total > keptCount;
    }
}
