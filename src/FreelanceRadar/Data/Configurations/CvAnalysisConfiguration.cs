using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class CvAnalysisConfiguration : IEntityTypeConfiguration<CvAnalysis>
{
    public void Configure(EntityTypeBuilder<CvAnalysis> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.ErrorMessage).HasMaxLength(1000);

        builder.HasOne(a => a.CvFile)
            .WithOne(f => f.Analysis)
            .HasForeignKey<CvAnalysis>(a => a.CvFileId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}