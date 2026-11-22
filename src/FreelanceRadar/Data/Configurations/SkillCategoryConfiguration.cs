using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class SkillCategoryConfiguration : IEntityTypeConfiguration<SkillCategory>
{
    public void Configure(EntityTypeBuilder<SkillCategory> builder)
    {
        builder.HasKey(x => new { x.SkillId, x.CategoryId });

        // These rows are only metadata about a skill/category, so they follow their parents (cascade).
        builder.HasOne(x => x.Skill)
            .WithMany(s => s.SkillCategories)
            .HasForeignKey(x => x.SkillId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Category)
            .WithMany(c => c.SkillCategories)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Cascade);

        // The primary key already serves "categories of a skill"; this serves "skills of a category".
        builder.HasIndex(x => x.CategoryId);

        builder.HasData(SeedData.SkillCategories);
    }
}
