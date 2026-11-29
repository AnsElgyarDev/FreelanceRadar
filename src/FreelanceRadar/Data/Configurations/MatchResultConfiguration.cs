using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class MatchResultConfiguration : IEntityTypeConfiguration<MatchResult>
{
    public void Configure(EntityTypeBuilder<MatchResult> builder)
    {
        builder.HasKey(m => m.Id);

        builder.Property(m => m.AnalysisJson).IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Opportunity>()
            .WithMany()
            .HasForeignKey(m => m.OpportunityId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(m => new { m.UserId, m.OpportunityId }).IsUnique();
        builder.HasIndex(m => new { m.UserId, m.Score });

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_MatchResults_Score",
            "[Score] >= 0 AND [Score] <= 100"));
    }
}
