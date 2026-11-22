using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class ExperienceConfiguration : IEntityTypeConfiguration<Experience>
{
    public void Configure(EntityTypeBuilder<Experience> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Title).IsRequired().HasMaxLength(150);
        builder.Property(e => e.Company).HasMaxLength(150);
        builder.Property(e => e.Description).HasMaxLength(2000);

        builder.HasOne(e => e.User)
            .WithMany(u => u.Experiences)
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => e.UserId);

        builder.ToTable(t => t.HasCheckConstraint("CK_Experiences_DateRange",
            "[EndDate] IS NULL OR [EndDate] >= [StartDate]"));
    }
}
