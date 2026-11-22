using FreelanceRadar.Models;

namespace FreelanceRadar.Data;

public static class SeedData
{
    private static readonly string[] SkillNames =
    [
        "C#", ".NET", "ASP.NET Core", "Entity Framework", "SQL Server",
        "JavaScript", "TypeScript", "React", "Angular", "Vue.js",
        "Node.js", "Python", "Django", "Java", "Spring Boot",
        "PHP", "Laravel", "Flutter", "Dart", "React Native",
        "Kotlin", "Swift", "HTML/CSS", "Tailwind CSS", "Figma",
        "UI/UX Design", "WordPress", "Docker", "Azure", "AWS",
        "Git", "REST APIs", "GraphQL", "Machine Learning", "Data Analysis",
        "SEO", "Content Writing", "Translation", "Graphic Design", "Video Editing"
    ];

    public static Skill[] Skills { get; } = SkillNames
        .Select((name, i) => new Skill
        {
            Id = i + 1,
            Name = name,
            NormalizedName = name.ToLowerInvariant(),
            IsActive = true
        })
        .ToArray();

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
}
