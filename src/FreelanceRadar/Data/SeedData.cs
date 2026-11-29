using FreelanceRadar.Models;

namespace FreelanceRadar.Data;

public static class SeedData
{
    private static readonly (string Name, string Slug)[] CategoryDefs =
    [
        ("Web Development", "web-development"),
        ("Mobile Development", "mobile-development"),
        ("Backend / API", "backend-api"),
        ("Data & AI", "data-ai"),
        ("UI/UX & Design", "ui-ux-design"),
        ("DevOps & Cloud", "devops-cloud"),
        ("Writing & Translation", "writing-translation"),
        ("Marketing & SEO", "marketing-seo"),
        ("Other", "other")
    ];

    public static Category[] Categories { get; } = CategoryDefs
        .Select((c, i) => new Category { Id = i + 1, Name = c.Name, Slug = c.Slug })
        .ToArray();

    private static readonly Dictionary<string, int> CategoryIdBySlug =
        Categories.ToDictionary(c => c.Slug, c => c.Id);

    private static (string Name, string[] CategorySlugs) S(string name, params string[] categorySlugs)
        => (name, categorySlugs);

    private static readonly (string Name, string[] CategorySlugs)[] SkillDefs =
    [
        S("C#", "backend-api"),
        S(".NET", "backend-api"),
        S("ASP.NET Core", "backend-api", "web-development"),
        S("Entity Framework", "backend-api"),
        S("SQL Server", "backend-api", "data-ai"),
        S("JavaScript", "web-development"),
        S("TypeScript", "web-development"),
        S("React", "web-development"),
        S("Angular", "web-development"),
        S("Vue.js", "web-development"),
        S("Node.js", "backend-api", "web-development"),
        S("Python", "backend-api", "data-ai"),
        S("Django", "backend-api", "web-development"),
        S("Java", "backend-api", "mobile-development"),
        S("Spring Boot", "backend-api"),
        S("PHP", "backend-api", "web-development"),
        S("Laravel", "backend-api", "web-development"),
        S("Flutter", "mobile-development"),
        S("Dart", "mobile-development"),
        S("React Native", "mobile-development"),
        S("Kotlin", "mobile-development", "backend-api"),
        S("Swift", "mobile-development"),
        S("HTML/CSS", "web-development"),
        S("Tailwind CSS", "web-development"),
        S("Figma", "ui-ux-design"),
        S("UI/UX Design", "ui-ux-design"),
        S("WordPress", "web-development"),
        S("Docker", "devops-cloud"),
        S("Azure", "devops-cloud"),
        S("AWS", "devops-cloud"),
        S("Git", "devops-cloud"),
        S("REST APIs", "backend-api", "web-development"),
        S("GraphQL", "backend-api", "web-development"),
        S("Machine Learning", "data-ai"),
        S("Data Analysis", "data-ai"),
        S("SEO", "marketing-seo"),
        S("Content Writing", "writing-translation", "marketing-seo"),
        S("Translation", "writing-translation"),
        S("Graphic Design", "ui-ux-design"),
        S("Video Editing", "other")
    ];

    public static Skill[] Skills { get; } = SkillDefs
        .Select((s, i) => new Skill
        {
            Id = i + 1,
            Name = s.Name,
            NormalizedName = s.Name.ToLowerInvariant(),
            IsActive = true
        })
        .ToArray();

    public static SkillCategory[] SkillCategories { get; } = SkillDefs
        .SelectMany((s, i) => s.CategorySlugs.Select(slug => new SkillCategory
        {
            SkillId = i + 1,
            CategoryId = CategoryIdBySlug[slug]
        }))
        .ToArray();

    private static readonly (string Name, string Slug)[] ProfessionalTrackDefs =
    [
        ("Backend Developer", "backend-developer"),
        ("Frontend Developer", "frontend-developer"),
        ("Full-Stack Developer", "full-stack-developer"),
        ("Mobile Developer", "mobile-developer"),
        ("Data & AI Engineer", "data-ai-engineer"),
        ("UI/UX Designer", "ui-ux-designer"),
        ("DevOps & Cloud Engineer", "devops-cloud-engineer"),
        ("Writer & Translator", "writer-translator"),
        ("Digital Marketer", "digital-marketer"),
        ("Other", "other")
    ];

    public static ProfessionalTrack[] ProfessionalTracks { get; } = ProfessionalTrackDefs
        .Select((t, i) => new ProfessionalTrack { Id = i + 1, Name = t.Name, Slug = t.Slug })
        .ToArray();

    private static readonly (string Name, string DisplayName, string Slug, string? Description)[] PlatformDefs =
    [
        ("Freelancer", "Freelancer.com", "freelancer", null),
        ("Upwork", "Upwork", "upwork", null),
        ("Mostaql", "Mostaql", "mostaql", null),
        ("Nafezly", "Nafezly", "nafezly", null),
        ("Khamsat", "Khamsat", "khamsat", "Predefined services and project marketplace." )
    ];

    public static Platform[] Platforms { get; } = PlatformDefs
        .Select((p, i) => new Platform
        {
            Id = i + 1,
            Name = p.Name,
            DisplayName = p.DisplayName,
            Slug = p.Slug,
            LogoUrl = null,
            Description = p.Description,
            IntegrationStatus = PlatformIntegrationStatus.Unsupported,
            IsEnabled = true,
            IsOfficialIntegrationAvailable = false
        })
        .ToArray();

    private static readonly DateTime SeedTimestamp = new(2026, 11, 25, 12, 0, 0, DateTimeKind.Utc);

    private static readonly (int Id, int PlatformId, string Name)[] ClientDefs =
    [
        (1, 1, "Northwind Demo"),
        (2, 2, "Contoso Sample"),
        (3, 3, "Dar Alamal Demo"),
        (4, 4, "Future Labs Demo"),
        (5, 5, "Khamsat Demo")
    ];

    public static Client[] Clients { get; } = ClientDefs
        .Select(c => new Client
        {
            Id = c.Id,
            PlatformId = c.PlatformId,
            ExternalClientId = $"demo-client-{c.Id}",
            DisplayName = c.Name,
            CreatedAt = SeedTimestamp,
            UpdatedAt = SeedTimestamp
        })
        .ToArray();

    private static readonly (int Id, int PlatformId, int ClientId, int CategoryId, string Title, OpportunityBudgetType BudgetType, decimal Min, decimal Max, ExperienceLevel Level)[] OpportunityDefs =
    [
        (1, 1, 1, 3, "Build ASP.NET Core API", OpportunityBudgetType.Fixed, 600m, 1200m, ExperienceLevel.Mid),
        (2, 2, 2, 1, "React Dashboard Redesign", OpportunityBudgetType.Hourly, 25m, 45m, ExperienceLevel.Senior),
        (3, 3, 3, 1, "WordPress Business Website", OpportunityBudgetType.Fixed, 400m, 900m, ExperienceLevel.Junior),
        (4, 4, 4, 4, "Python Data Analysis Report", OpportunityBudgetType.Fixed, 350m, 700m, ExperienceLevel.Mid),
        (5, 5, 5, 5, "UI/UX Landing Page Concept", OpportunityBudgetType.Fixed, 250m, 550m, ExperienceLevel.Mid),
        (6, 2, 2, 6, "Azure Deployment Automation", OpportunityBudgetType.Hourly, 30m, 60m, ExperienceLevel.Senior)
    ];

    public static Opportunity[] Opportunities { get; } = OpportunityDefs
        .Select(o => new Opportunity
        {
            Id = o.Id,
            ExternalOpportunityId = $"demo-opportunity-{o.Id}",
            PlatformId = o.PlatformId,
            ClientId = o.ClientId,
            CategoryId = o.CategoryId,
            Title = o.Title,
            Description = $"Demo project: {o.Title}. This synthetic listing is for P1 UI and backend testing.",
            ProjectUrl = null,
            BudgetType = o.BudgetType,
            BudgetMin = o.Min,
            BudgetMax = o.Max,
            Currency = "USD",
            ExperienceLevel = o.Level,
            PublishedAt = new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc).AddDays(o.Id - 1),
            CollectedAt = SeedTimestamp,
            LastUpdatedAt = SeedTimestamp,
            SourceType = OpportunitySourceType.Demo,
            DataStatus = OpportunityDataStatus.Available,
            IsActive = true,
            CreatedAt = SeedTimestamp,
            UpdatedAt = SeedTimestamp
        })
        .ToArray();

    public static OpportunitySkill[] OpportunitySkills { get; } =
    [
        new OpportunitySkill { OpportunityId = 1, SkillId = 3, IsRequired = true, MinimumLevel = SkillLevel.Advanced },
        new OpportunitySkill { OpportunityId = 1, SkillId = 5, IsRequired = true, MinimumLevel = SkillLevel.Intermediate },
        new OpportunitySkill { OpportunityId = 2, SkillId = 7, IsRequired = true, MinimumLevel = SkillLevel.Advanced },
        new OpportunitySkill { OpportunityId = 2, SkillId = 8, IsRequired = true, MinimumLevel = SkillLevel.Advanced },
        new OpportunitySkill { OpportunityId = 3, SkillId = 27, IsRequired = true, MinimumLevel = SkillLevel.Intermediate },
        new OpportunitySkill { OpportunityId = 4, SkillId = 12, IsRequired = true, MinimumLevel = SkillLevel.Advanced },
        new OpportunitySkill { OpportunityId = 4, SkillId = 35, IsRequired = true, MinimumLevel = SkillLevel.Intermediate },
        new OpportunitySkill { OpportunityId = 5, SkillId = 25, IsRequired = true, MinimumLevel = SkillLevel.Advanced },
        new OpportunitySkill { OpportunityId = 5, SkillId = 26, IsRequired = true, MinimumLevel = SkillLevel.Advanced },
        new OpportunitySkill { OpportunityId = 6, SkillId = 28, IsRequired = true, MinimumLevel = SkillLevel.Advanced },
        new OpportunitySkill { OpportunityId = 6, SkillId = 29, IsRequired = true, MinimumLevel = SkillLevel.Advanced }
    ];
}