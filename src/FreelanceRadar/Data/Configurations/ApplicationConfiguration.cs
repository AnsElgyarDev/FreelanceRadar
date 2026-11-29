using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class ApplicationConfiguration : IEntityTypeConfiguration<Application>
{
    public void Configure(EntityTypeBuilder<Application> builder)
    {
        builder.HasKey(a => a.Id);

        builder.HasOne(a => a.User)
            .WithMany(u => u.Applications)
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.Opportunity)
            .WithMany()
            .HasForeignKey(a => a.OpportunityId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(a => a.Platform)
            .WithMany()
            .HasForeignKey(a => a.PlatformId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(a => a.ProjectTitleSnapshot).IsRequired().HasMaxLength(300);
        builder.Property(a => a.ProjectDescriptionSnapshot).HasMaxLength(10000);
        builder.Property(a => a.ProjectUrl).HasMaxLength(500);
        builder.Property(a => a.BudgetMinSnapshot).HasPrecision(18, 2);
        builder.Property(a => a.BudgetMaxSnapshot).HasPrecision(18, 2);
        builder.Property(a => a.CurrencySnapshot).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        builder.Property(a => a.BudgetTypeSnapshot).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.SubmittedProposalSnapshot).HasMaxLength(10000);
        builder.Property(a => a.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.SourceType).IsRequired().HasConversion<string>().HasMaxLength(40);
        builder.Property(a => a.StatusSource).IsRequired().HasConversion<string>().HasMaxLength(30);
        builder.Property(a => a.Notes).HasMaxLength(2000);

        builder.HasIndex(a => new { a.UserId, a.ApplicationDate });
        builder.HasIndex(a => new { a.UserId, a.Status });
        builder.HasIndex(a => a.OpportunityId);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Applications_BudgetRange",
                "[BudgetMinSnapshot] IS NULL OR [BudgetMaxSnapshot] IS NULL OR [BudgetMinSnapshot] <= [BudgetMaxSnapshot]");
        });
    }
}
