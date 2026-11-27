using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class EducationConfiguration : IEntityTypeConfiguration<Education>
{
    public void Configure(EntityTypeBuilder<Education> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Institution).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Degree).IsRequired().HasMaxLength(150);
        builder.Property(e => e.FieldOfStudy).HasMaxLength(150);
        builder.Property(e => e.Description).HasMaxLength(2000);

        builder.HasOne(e => e.User)
            .WithMany(u => u.Educations)
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => e.UserId);

        builder.ToTable(t => t.HasCheckConstraint("CK_Educations_DateRange",
            "[StartDate] IS NULL OR [GraduationDate] IS NULL OR [GraduationDate] >= [StartDate]"));
    }
}