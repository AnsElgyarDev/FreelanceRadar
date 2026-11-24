using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class UserSkillConfiguration : IEntityTypeConfiguration<UserSkill>
{
    public void Configure(EntityTypeBuilder<UserSkill> builder)
    {
        builder.HasKey(x => new { x.UserId, x.SkillId });

        builder.HasOne(x => x.User)
            .WithMany(u => u.UserSkills)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Skill)
            .WithMany(s => s.UserSkills)
            .HasForeignKey(x => x.SkillId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.Level).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.YearsOfExperience).HasPrecision(1, 3);


        builder.ToTable(t => t.HasCheckConstraint("CK_UserSkills_Years",
            "[YearsOfExperience] IS NULL OR [YearsOfExperience] <= 60"));
    }
}
