using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;

namespace FreelanceRadar.Endpoints;

public static class UserPreferenceEndpoints
{
    public static IEndpointRouteBuilder MapUserPreferenceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/preferences")
            .WithTags("Preferences")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/", Get);
        group.MapPut("/", Update);

        return app;
    }

    private static UserPreferenceResponse ToResponse(UserPreference preference) => new(
        preference.Language.ToString(),
        preference.Theme.ToString(),
        preference.PreferredBudgetType.ToString(),
        preference.NewMatchingOpportunities,
        preference.StrongMatches,
        preference.ApplicationStatusUpdates,
        preference.NewInvitations,
        preference.ImportantPlatformUpdates,
        preference.Reminders,
        preference.UpdatedAt);

    private static async Task<IResult> Get(ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var preference = await db.UserPreferences.AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId);
        return Results.Ok(ToResponse(preference ?? new UserPreference()));
    }

    private static async Task<IResult> Update(
        UpdateUserPreferenceRequest request,
        ClaimsPrincipal principal,
        AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();

        var v = new FieldErrors();
        var language = v.EnumValue<PreferenceLanguage>("language", request.Language);
        var theme = v.EnumValue<PreferenceTheme>("theme", request.Theme);
        var budgetType = v.EnumValue<PreferredBudgetType>("preferredBudgetType", request.PreferredBudgetType);

        if (string.IsNullOrWhiteSpace(request.Language))
            v.Add("language", "language is required.");
        if (string.IsNullOrWhiteSpace(request.Theme))
            v.Add("theme", "theme is required.");
        if (string.IsNullOrWhiteSpace(request.PreferredBudgetType))
            v.Add("preferredBudgetType", "preferredBudgetType is required.");
        if (request.NewMatchingOpportunities is null)
            v.Add("newMatchingOpportunities", "newMatchingOpportunities is required.");
        if (request.StrongMatches is null)
            v.Add("strongMatches", "strongMatches is required.");
        if (request.ApplicationStatusUpdates is null)
            v.Add("applicationStatusUpdates", "applicationStatusUpdates is required.");
        if (request.NewInvitations is null)
            v.Add("newInvitations", "newInvitations is required.");
        if (request.ImportantPlatformUpdates is null)
            v.Add("importantPlatformUpdates", "importantPlatformUpdates is required.");
        if (request.Reminders is null)
            v.Add("reminders", "reminders is required.");
        if (v.HasErrors) return v.ToResult();

        var preference = await db.UserPreferences.FirstOrDefaultAsync(p => p.UserId == userId);
        if (preference is null)
        {
            preference = new UserPreference { UserId = userId };
            db.UserPreferences.Add(preference);
        }

        preference.Language = language!.Value;
        preference.Theme = theme!.Value;
        preference.PreferredBudgetType = budgetType!.Value;
        preference.NewMatchingOpportunities = request.NewMatchingOpportunities!.Value;
        preference.StrongMatches = request.StrongMatches!.Value;
        preference.ApplicationStatusUpdates = request.ApplicationStatusUpdates!.Value;
        preference.NewInvitations = request.NewInvitations!.Value;
        preference.ImportantPlatformUpdates = request.ImportantPlatformUpdates!.Value;
        preference.Reminders = request.Reminders!.Value;
        preference.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return Results.Ok(ToResponse(preference));
    }
}
