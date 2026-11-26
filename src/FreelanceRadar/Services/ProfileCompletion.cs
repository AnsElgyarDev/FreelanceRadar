using FreelanceRadar.Models;

namespace FreelanceRadar.Services;

public record ProfileSections(bool PersonalInfo, bool SkillsOrCv, bool Experience, bool Portfolio, bool WorkPreferences);

public record ProfileCompletionResult(int Percentage, bool IsCompleted, ProfileSections Sections);

public static class ProfileCompletion
{
    public const int CompletedThreshold = 80;

    public static ProfileCompletionResult Calculate(
        FreelancerProfile p, int skillCount, int experienceCount, int portfolioCount)
    {
        var personal = !string.IsNullOrWhiteSpace(p.FullName)
                    && !string.IsNullOrWhiteSpace(p.Headline)
                    && !string.IsNullOrWhiteSpace(p.Country)
                    && !string.IsNullOrWhiteSpace(p.Bio);
        var skills = skillCount > 0;
        var experience = experienceCount > 0;
        var portfolio = portfolioCount > 0;
        var prefs = p.PreferredBudgetMin is not null || p.PreferredBudgetMax is not null;

        // Brief weights: Personal 10, Skills/CV 30, Experience 20, Portfolio 20, Preferences 10.
        // Education/Certifications (10) don't exist yet, so we normalize over 90.
        var earned = (personal ? 10 : 0) + (skills ? 30 : 0) + (experience ? 20 : 0)
                   + (portfolio ? 20 : 0) + (prefs ? 10 : 0);
        var percentage = earned * 100 / 90;

        return new ProfileCompletionResult(
            percentage,
            percentage >= CompletedThreshold,
            new ProfileSections(personal, skills, experience, portfolio, prefs));
    }
}