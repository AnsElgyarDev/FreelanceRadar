using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class FreelancerProfileConfiguration : IEntityTypeConfiguration<FreelancerProfile>
{
    public void Configure(EntityTypeBuilder<FreelancerProfile> builder)
    {
        builder.HasKey(p => p.Id);

        builder.HasOne(p => p.User)
            .WithOne(u => u.Profile)
            .HasForeignKey<FreelancerProfile>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(p => p.FullName).IsRequired().HasMaxLength(100);
        builder.Property(p => p.Headline).HasMaxLength(150);
        builder.Property(p => p.Bio).HasMaxLength(2000);
        builder.Property(p => p.Country).HasMaxLength(100);
        builder.Property(p => p.City).HasMaxLength(100);
        builder.Property(p => p.TimeZone).HasMaxLength(100);
        builder.Property(p => p.PhoneNumber).HasMaxLength(30);
        builder.Property(p => p.AdditionalEmail).HasMaxLength(256);
        builder.Property(p => p.LinkedInUrl).HasMaxLength(500);
        builder.Property(p => p.GitHubUrl).HasMaxLength(500);
        builder.Property(p => p.PortfolioWebsiteUrl).HasMaxLength(500);

        builder.Property(p => p.ExperienceLevel).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Availability).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.PreferredWorkType).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.PreferredBudgetType).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.YearsOfExperience).HasPrecision(3, 1);

        builder.Property(p => p.PreferredBudgetMin).HasPrecision(18, 2);
        builder.Property(p => p.PreferredBudgetMax).HasPrecision(18, 2);
        builder.Property(p => p.PreferredCurrency).HasMaxLength(3).IsFixedLength().IsUnicode(false);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_FreelancerProfiles_BudgetRange",
                "[PreferredBudgetMin] IS NULL OR [PreferredBudgetMax] IS NULL OR [PreferredBudgetMin] <= [PreferredBudgetMax]");
            t.HasCheckConstraint("CK_FreelancerProfiles_Years",
                "[YearsOfExperience] IS NULL OR ([YearsOfExperience] >= 0 AND [YearsOfExperience] <= 60)");
        });
    }
}