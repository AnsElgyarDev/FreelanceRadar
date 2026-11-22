using FreelanceRadar.Models;

namespace FreelanceRadar.Data;

// Static reference data (seeded by migrations). RULES ("open to add, never modify"):
//  - Ids are positional and fixed forever: only APPEND new items at the END of a list.
//  - Never reorder or remove items. To hide a skill, set IsActive = false in a new migration.
//  - A skill may belong to several categories (many-to-many through SkillCategories).
//  - Static field/property initializers run top to bottom: keep the order of this file.
public static class SeedData
{
    // ---------------- Categories ----------------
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

    // ---------------- Skills (with their category slugs) ----------------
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

    // An unknown slug throws KeyNotFoundException at startup (fail fast on typos).
    public static SkillCategory[] SkillCategories { get; } = SkillDefs
        .SelectMany((s, i) => s.CategorySlugs.Select(slug => new SkillCategory
        {
            SkillId = i + 1,
            CategoryId = CategoryIdBySlug[slug]
        }))
        .ToArray();
}
