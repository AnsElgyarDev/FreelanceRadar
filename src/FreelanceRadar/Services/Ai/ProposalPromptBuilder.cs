using System.Text.Json;
using FreelanceRadar.Models;

namespace FreelanceRadar.Services.Ai;

public static class ProposalPromptBuilder
{
    private const int MaxRequiredSkills = 20;

    public static string BuildQuestionOrProposalPrompt(
        Opportunity opportunity,
        ProfessionalContext? context,
        IReadOnlyDictionary<string, string>? approvedAnswers,
        string? additionalInstructions)
    {
        var contextJson = JsonSerializer.Serialize(context, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
        var approvedJson = JsonSerializer.Serialize(approvedAnswers ?? new Dictionary<string, string>());
        var requiredSkills = opportunity.OpportunitySkills
            .Where(s => s.IsRequired)
            .Select(s => s.Skill.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Take(MaxRequiredSkills)
            .ToArray();

        return "Return only valid JSON using this exact schema: {\"mode\":\"questions\"|\"proposals\",\"questions\":[{\"key\":\"string\",\"question\":\"string\"}],\"proposals\":[{\"style\":\"ShortDirect\"|\"CreativePersuasive\"|\"DetailedProfessional\",\"content\":\"string\"}]}. " +
               "Mode questions means essential approved or confirmed information is missing; ask 4 to 5 short questions maximum. " +
               "Mode proposals means return exactly three meaningfully different proposals, one for each style. " +
               "Use only confirmed professional context, the opportunity, additional instructions, and approved answers below. " +
               "Do not invent experience, skills, portfolio projects, delivery facts, credentials, or client claims. " +
               "Unapproved answers are not present; approved answers are user-verified facts only. " +
               $"Opportunity: {JsonSerializer.Serialize(new { opportunity.Id, opportunity.Title, opportunity.Description, opportunity.BudgetMin, opportunity.BudgetMax, opportunity.Currency, ExperienceLevel = opportunity.ExperienceLevel?.ToString(), RequiredSkills = requiredSkills })}. " +
               $"ConfirmedContext: {contextJson}. ApprovedAnswers: {approvedJson}. AdditionalInstructions: {additionalInstructions ?? string.Empty}";
    }
}
