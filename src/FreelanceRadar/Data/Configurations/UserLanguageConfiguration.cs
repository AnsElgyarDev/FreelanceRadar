using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class UserLanguageConfiguration : IEntityTypeConfiguration<UserLanguage>
{
    public void Configure(EntityTypeBuilder<UserLanguage> builder)
    {
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Language).IsRequired().HasMaxLength(100);
        builder.Property(l => l.ProficiencyLevel).IsRequired().HasConversion<string>().HasMaxLength(20);

        builder.HasOne(l => l.User)
            .WithMany(u => u.UserLanguages)
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(l => new { l.UserId, l.Language }).IsUnique();
    }
}