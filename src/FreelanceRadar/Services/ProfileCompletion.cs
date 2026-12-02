using FreelanceRadar.Models;

namespace FreelanceRadar.Services;

public record ProfileSections(bool PersonalInfo, bool SkillsOrCv, bool Experience, bool Portfolio, bool WorkPreferences, bool EducationOrCertifications);

public record ProfileCompletionResult(int Percentage, bool IsCompleted, ProfileSections Sections);

public static class ProfileCompletion
{
    public const int CompletedThreshold = 80;

    public static ProfileCompletionResult Calculate(
        FreelancerProfile p, int skillCount, bool hasCv, int experienceCount, int portfolioCount,
        int educationCount, int certificationCount)
    {
        var personal = !string.IsNullOrWhiteSpace(p.FullName)
                    && !string.IsNullOrWhiteSpace(p.Headline)
                    && !string.IsNullOrWhiteSpace(p.Country)
                    && !string.IsNullOrWhiteSpace(p.Bio);
        var skills = skillCount > 0 || hasCv;
        var experience = experienceCount > 0;
        var portfolio = portfolioCount > 0;
        var prefs = p.PreferredBudgetMin is not null || p.PreferredBudgetMax is not null;
        var education = educationCount > 0 || certificationCount > 0;

        var percentage = (personal ? 10 : 0) + (skills ? 30 : 0) + (experience ? 20 : 0)
                       + (portfolio ? 20 : 0) + (prefs ? 10 : 0) + (education ? 10 : 0);

        return new ProfileCompletionResult(
            percentage,
            percentage >= CompletedThreshold,
            new ProfileSections(personal, skills, experience, portfolio, prefs, education));
    }
}
