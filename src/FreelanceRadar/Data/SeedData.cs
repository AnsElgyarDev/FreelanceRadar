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
}