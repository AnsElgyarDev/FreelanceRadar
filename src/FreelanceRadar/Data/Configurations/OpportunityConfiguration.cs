using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class OpportunityConfiguration : IEntityTypeConfiguration<Opportunity>
{
    public void Configure(EntityTypeBuilder<Opportunity> builder)
    {
        builder.HasKey(o => o.Id);

        builder.Property(o => o.ExternalOpportunityId).HasMaxLength(200);
        builder.HasIndex(o => new { o.PlatformId, o.ExternalOpportunityId }).IsUnique();
        builder.Property(o => o.Title).IsRequired().HasMaxLength(300);
        builder.Property(o => o.Description).IsRequired().HasMaxLength(10000);
        builder.Property(o => o.ProjectUrl).HasMaxLength(500);
        builder.Property(o => o.BudgetType).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.BudgetMin).HasPrecision(18, 2);
        builder.Property(o => o.BudgetMax).HasPrecision(18, 2);
        builder.Property(o => o.Currency).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        builder.Property(o => o.ExperienceLevel).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.SourceType).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.DataStatus).IsRequired().HasConversion<string>().HasMaxLength(20);

        builder.HasOne(o => o.Platform)
            .WithMany()
            .HasForeignKey(o => o.PlatformId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(o => o.Category)
            .WithMany()
            .HasForeignKey(o => o.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(o => o.Client)
            .WithMany(c => c.Opportunities)
            .HasForeignKey(o => o.ClientId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(o => o.PublishedAt);
        builder.HasIndex(o => o.IsActive);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Opportunities_BudgetRange",
                "[BudgetMin] IS NULL OR [BudgetMax] IS NULL OR [BudgetMin] <= [BudgetMax]");
        });

        builder.HasData(SeedData.Opportunities);
    }
}
