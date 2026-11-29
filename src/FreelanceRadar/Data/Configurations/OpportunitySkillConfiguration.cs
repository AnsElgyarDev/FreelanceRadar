using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class OpportunitySkillConfiguration : IEntityTypeConfiguration<OpportunitySkill>
{
    public void Configure(EntityTypeBuilder<OpportunitySkill> builder)
    {
        builder.HasKey(x => new { x.OpportunityId, x.SkillId });

        builder.HasOne(x => x.Opportunity)
            .WithMany(o => o.OpportunitySkills)
            .HasForeignKey(x => x.OpportunityId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Skill)
            .WithMany()
            .HasForeignKey(x => x.SkillId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.MinimumLevel).HasConversion<string>().HasMaxLength(20);

        builder.HasData(SeedData.OpportunitySkills);
    }
}
