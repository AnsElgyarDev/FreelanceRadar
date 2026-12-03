using System.Net.Mail;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;
using FreelanceRadar.Services;

namespace FreelanceRadar.Endpoints;

public static partial class ProfileEndpoints
{
    [GeneratedRegex("^[A-Z]{3}$")]
    private static partial Regex CurrencyRegex();

    public static IEndpointRouteBuilder MapProfileEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/profile/me")
            .WithTags("Profile")
            .RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/", GetProfile)
            .Produces<ProfileResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/", UpsertProfile)
            .Produces<ProfileResponse>(StatusCodes.Status201Created)
            .Produces<ProfileResponse>()
            .ProducesValidationProblem();

        group.MapPut("/categories", SetCategories)
            .Produces<List<CategoryResponse>>()
            .ProducesValidationProblem();

        group.MapPut("/skills", SetSkills)
            .Produces<List<ProfileSkillResponse>>()
            .ProducesValidationProblem();

        return app;
    }

    private static async Task<IResult> GetProfile(ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var profile = await db.FreelancerProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId);
        if (profile is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Profile not found.",
                detail: "Create it first with PUT /api/profile/me.");
        }

        return Results.Ok(await BuildProfileAsync(db, userId, profile));
    }

    private static string? OptionalEmail(FieldErrors v, string field, string? value)
    {
        var text = v.Text(field, value, false, 200);
        if (text is null) return null;
        if (!MailAddress.TryCreate(text, out var mail) || mail.Address != text)
            v.Add(field, $"{field} must be a valid email address.");
        return text;
    }

    private static async Task<IResult> UpsertProfile(UpsertProfileRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();

        var v = new FieldErrors();
        var fullName = v.Text("fullName", request.FullName, true, 100);
        var headline = v.Text("headline", request.Headline, false, 150);
        var bio = v.Text("bio", request.Bio, false, 2000);
        var country = v.Text("country", request.Country, false, 100);
        var city = v.Text("city", request.City, false, 100);
        var timeZone = v.Text("timeZone", request.TimeZone, false, 100);
        var phone = v.Text("phoneNumber", request.PhoneNumber, false, 30);
        var additionalEmail = OptionalEmail(v, "additionalEmail", request.AdditionalEmail);
        var linkedIn = v.Url("linkedInUrl", request.LinkedInUrl);
        var gitHub = v.Url("gitHubUrl", request.GitHubUrl);
        var website = v.Url("portfolioWebsiteUrl", request.PortfolioWebsiteUrl);
        v.Years("yearsOfExperience", request.YearsOfExperience);
        var level = v.EnumValue<ExperienceLevel>("experienceLevel", request.ExperienceLevel);
        var availability = v.EnumValue<Availability>("availability", request.Availability);
        var workType = v.EnumValue<WorkType>("preferredWorkType", request.PreferredWorkType);
        var budgetType = v.EnumValue<PreferredBudgetType>("preferredBudgetType", request.PreferredBudgetType)
                         ?? PreferredBudgetType.Any;

        v.Money("preferredBudgetMin", request.PreferredBudgetMin);
        v.Money("preferredBudgetMax", request.PreferredBudgetMax);
        if (request.PreferredBudgetMin is not null && request.PreferredBudgetMax is not null &&
            request.PreferredBudgetMin > request.PreferredBudgetMax)
        {
            v.Add("preferredBudgetMin", "preferredBudgetMin must be less than or equal to preferredBudgetMax.");
        }

        var currency = request.PreferredCurrency?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(currency)) currency = null;
        if (currency is not null && !CurrencyRegex().IsMatch(currency))
            v.Add("preferredCurrency", "preferredCurrency must be 3 English letters, e.g. USD, EGP, EUR.");
        if ((request.PreferredBudgetMin is not null || request.PreferredBudgetMax is not null) && currency is null)
            v.Add("preferredCurrency", "preferredCurrency is required when a budget is given.");

        if (v.HasErrors) return v.ToResult();

        var profile = await db.FreelancerProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
        var isNew = profile is null;
        if (profile is null)
        {
            if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();
            profile = new FreelancerProfile { UserId = userId };
            db.FreelancerProfiles.Add(profile);
        }

        profile.FullName = fullName!;
        profile.Headline = headline;
        profile.Bio = bio;
        profile.Country = country;
        profile.City = city;
        profile.TimeZone = timeZone;
        profile.PhoneNumber = phone;
        profile.AdditionalEmail = additionalEmail;
        profile.LinkedInUrl = linkedIn;
        profile.GitHubUrl = gitHub;
        profile.PortfolioWebsiteUrl = website;
        profile.YearsOfExperience = (decimal?)request.YearsOfExperience;
        profile.ExperienceLevel = level;
        profile.Availability = availability;
        profile.PreferredWorkType = workType;
        profile.PreferredBudgetMin = request.PreferredBudgetMin;
        profile.PreferredBudgetMax = request.PreferredBudgetMax;
        profile.PreferredCurrency = currency;
        profile.PreferredBudgetType = budgetType;

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException) when (isNew)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Profile already exists.");
        }

        var response = await BuildProfileAsync(db, userId, profile);
        return isNew ? Results.Created("/api/profile/me", response) : Results.Ok(response);
    }

    private static async Task<IResult> SetCategories(SetCategoriesRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (request.CategoryIds is not { } ids)
            return FieldErrors.Single("categoryIds", "categoryIds is required (send [] to clear).");

        var v = new FieldErrors();
        if (ids.Count > 20) v.Add("categoryIds", "At most 20 categories.");
        if (ids.Distinct().Count() != ids.Count) v.Add("categoryIds", "Duplicate ids are not allowed.");

        var known = await db.Categories.Where(c => ids.Contains(c.Id)).Select(c => c.Id).ToListAsync();
        var unknown = ids.Except(known).ToList();
        if (unknown.Count > 0) v.Add("categoryIds", $"Unknown category ids: {string.Join(", ", unknown)}.");
        if (v.HasErrors) return v.ToResult();

        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();

        var current = await db.UserCategories.Where(uc => uc.UserId == userId).ToListAsync();
        db.UserCategories.RemoveRange(current.Where(uc => !ids.Contains(uc.CategoryId)));

        var currentIds = current.Select(uc => uc.CategoryId).ToHashSet();
        foreach (var id in ids.Where(i => !currentIds.Contains(i)))
            db.UserCategories.Add(new UserCategory { UserId = userId, CategoryId = id });

        await db.SaveChangesAsync();
        return Results.Ok(await LoadCategoriesAsync(db, userId));
    }

    private static async Task<IResult> SetSkills(SetSkillsRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!principal.TryGetUserId(out var userId)) return Results.Unauthorized();
        if (request.Skills is not { } inputs)
            return FieldErrors.Single("skills", "skills is required (send [] to clear).");

        var v = new FieldErrors();
        if (inputs.Count > 100) v.Add("skills", "At most 100 skills.");

        var parsed = new List<(int SkillId, SkillLevel? Level, decimal? Years)>();
        for (var i = 0; i < inputs.Count; i++)
        {
            var s = inputs[i];
            if (s is null)
            {
                v.Add($"skills[{i}]", "must not be null.");
                continue;
            }
            if (s.SkillId <= 0) v.Add($"skills[{i}].skillId", "skillId is required.");
            var level = v.EnumValue<SkillLevel>($"skills[{i}].level", s.Level);
            v.Years($"skills[{i}].yearsOfExperience", s.YearsOfExperience);
            parsed.Add((s.SkillId, level, s.YearsOfExperience));
        }

        var ids = parsed.Select(p => p.SkillId).ToList();
        if (ids.Distinct().Count() != ids.Count) v.Add("skills", "Duplicate skillId values are not allowed.");

        var valid = await db.Skills.Where(s => ids.Contains(s.Id) && s.IsActive).Select(s => s.Id).ToListAsync();
        var unknown = ids.Where(i => i > 0).Except(valid).ToList();
        if (unknown.Count > 0) v.Add("skills", $"Unknown or inactive skill ids: {string.Join(", ", unknown)}.");
        if (v.HasErrors) return v.ToResult();

        if (!await db.IsActiveUserAsync(userId)) return Results.Unauthorized();

        var wanted = parsed.ToDictionary(p => p.SkillId);
        var current = await db.UserSkills.Where(us => us.UserId == userId).ToListAsync();

        db.UserSkills.RemoveRange(current.Where(us => !wanted.ContainsKey(us.SkillId)));

        foreach (var us in current.Where(us => wanted.ContainsKey(us.SkillId)))
        {
            var w = wanted[us.SkillId];
            us.Level = w.Level;
            us.YearsOfExperience = w.Years;
        }

        var currentIds = current.Select(us => us.SkillId).ToHashSet();
        foreach (var p in parsed.Where(p => !currentIds.Contains(p.SkillId)))
        {
            db.UserSkills.Add(new UserSkill
            {
                UserId = userId,
                SkillId = p.SkillId,
                Level = p.Level,
                YearsOfExperience = p.Years
            });
        }

        await db.SaveChangesAsync();
        return Results.Ok(await LoadSkillsAsync(db, userId));
    }

    internal static async Task<List<CategoryResponse>> LoadCategoriesAsync(AppDbContext db, Guid userId) =>
        await db.UserCategories.AsNoTracking()
            .Where(uc => uc.UserId == userId)
            .OrderBy(uc => uc.CategoryId)
            .Select(uc => new CategoryResponse(uc.Category.Id, uc.Category.Name, uc.Category.Slug))
            .ToListAsync();

    internal static async Task<List<ProfileSkillResponse>> LoadSkillsAsync(AppDbContext db, Guid userId)
    {
        var rows = await db.UserSkills.AsNoTracking()
            .Where(us => us.UserId == userId)
            .OrderBy(us => us.Skill.Name)
            .Select(us => new { us.SkillId, us.Skill.Name, us.Level, us.YearsOfExperience })
            .ToListAsync();

        return rows
            .Select(r => new ProfileSkillResponse(r.SkillId, r.Name, r.Level?.ToString(), r.YearsOfExperience))
            .ToList();
    }

    internal static async Task<ProfileResponse> BuildProfileAsync(AppDbContext db, Guid userId, FreelancerProfile profile)
    {
        var categories = await LoadCategoriesAsync(db, userId);
        var skills = await LoadSkillsAsync(db, userId);
        var hasCv = await db.CvFiles.AsNoTracking().AnyAsync(cv => cv.UserId == userId);

        var experiences = await db.Experiences.AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.StartDate)
            .Select(e => new ExperienceResponse(e.Id, e.Title, e.Company, e.StartDate, e.EndDate, e.Description))
            .ToListAsync();

        var portfolios = await db.Portfolios.AsNoTracking()
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CompletedAt)
            .ThenByDescending(p => p.Id)
            .Select(p => new PortfolioResponse(p.Id, p.ProjectName, p.Description, p.Role, p.Technologies,
                p.ProjectUrl, p.ImageUrl, p.CompletedAt, p.CreatedAt, p.UpdatedAt))
            .ToListAsync();

        var educations = await db.Educations.AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.GraduationDate)
            .ThenByDescending(e => e.Id)
            .Select(e => new EducationResponse(e.Id, e.Institution, e.Degree, e.FieldOfStudy, e.StartDate,
                e.GraduationDate, e.Description, e.CreatedAt, e.UpdatedAt))
            .ToListAsync();

        var certifications = await db.Certifications.AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.IssueDate)
            .ThenByDescending(c => c.Id)
            .Select(c => new CertificationResponse(c.Id, c.CertificateName, c.IssuingOrganization, c.IssueDate,
                c.ExpiryDate, c.CredentialId, c.CredentialUrl, c.CreatedAt, c.UpdatedAt))
            .ToListAsync();

        var languageRows = await db.UserLanguages.AsNoTracking()
            .Where(l => l.UserId == userId)
            .OrderBy(l => l.Id)
            .Select(l => new { l.Id, l.Language, l.ProficiencyLevel })
            .ToListAsync();
        var languages = languageRows
            .Select(l => new LanguageResponse(l.Id, l.Language, l.ProficiencyLevel.ToString()))
            .ToList();

        var trackRows = await db.UserProfessionalTracks.AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.ProfessionalTrack.Name)
            .Select(t => new { t.ProfessionalTrackId, t.ProfessionalTrack.Name, t.ProfessionalTrack.Slug, t.Level })
            .ToListAsync();
        var tracks = trackRows
            .Select(t => new UserTrackResponse(t.ProfessionalTrackId, t.Name, t.Slug,
                t.Level == ExperienceLevel.Mid ? "Mid-Level" : t.Level.ToString()))
            .ToList();

        var c2 = ProfileCompletion.Calculate(profile, skills.Count, hasCv, experiences.Count, portfolios.Count, educations.Count, certifications.Count);

        var photoUrl = await db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.ProfilePhotoUrl).FirstOrDefaultAsync();
        
        return new ProfileResponse(
            profile.Id,
            profile.FullName,
            profile.Headline,
            profile.Bio,
            profile.Country,
            profile.City,
            profile.TimeZone,
            profile.PhoneNumber,
            profile.AdditionalEmail,
            profile.LinkedInUrl,
            profile.GitHubUrl,
            profile.PortfolioWebsiteUrl,
            photoUrl,
            profile.YearsOfExperience,
            profile.ExperienceLevel?.ToString(),
            profile.Availability?.ToString(),
            profile.PreferredWorkType?.ToString(),
            profile.PreferredBudgetMin,
            profile.PreferredBudgetMax,
            profile.PreferredCurrency,
            profile.PreferredBudgetType.ToString(),
            categories,
            skills,
            experiences,
            portfolios,
            educations,
            certifications,
            languages,
            tracks,
            profile.CreatedAt,
            profile.UpdatedAt,
            c2.Percentage,
            c2.IsCompleted,
            new ProfileSectionsResponse(c2.Sections.PersonalInfo, c2.Sections.SkillsOrCv,
                c2.Sections.Experience, c2.Sections.Portfolio, c2.Sections.WorkPreferences,
                c2.Sections.EducationOrCertifications));
    }
}
