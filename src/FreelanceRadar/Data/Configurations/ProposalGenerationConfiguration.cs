using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class ProposalGenerationConfiguration : IEntityTypeConfiguration<ProposalGeneration>
{
    public void Configure(EntityTypeBuilder<ProposalGeneration> builder)
    {
        builder.HasKey(g => g.Id);
        builder.HasOne(g => g.User).WithMany().HasForeignKey(g => g.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(g => g.Opportunity).WithMany().HasForeignKey(g => g.OpportunityId).OnDelete(DeleteBehavior.SetNull);
        builder.Property(g => g.AdditionalInstructions).HasMaxLength(2000);
        builder.Property(g => g.QuestionsJson).HasMaxLength(10000);
        builder.Property(g => g.AnswersJson).HasMaxLength(10000);
        builder.Property(g => g.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(g => new { g.UserId, g.OpportunityId, g.CreatedAt });
    }
}
