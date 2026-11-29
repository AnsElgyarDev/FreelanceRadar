using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class UserPreferenceConfiguration : IEntityTypeConfiguration<UserPreference>
{
    public void Configure(EntityTypeBuilder<UserPreference> builder)
    {
        builder.HasKey(p => p.Id);

        builder.HasOne(p => p.User)
            .WithOne(u => u.Preferences)
            .HasForeignKey<UserPreference>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => p.UserId).IsUnique();
        builder.Property(p => p.Language).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Theme).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.PreferredBudgetType).IsRequired().HasConversion<string>().HasMaxLength(20);
    }
}
