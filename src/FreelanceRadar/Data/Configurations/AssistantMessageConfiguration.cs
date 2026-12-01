using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class AssistantMessageConfiguration : IEntityTypeConfiguration<AssistantMessage>
{
    public void Configure(EntityTypeBuilder<AssistantMessage> builder)
    {
        builder.HasKey(m => m.Id);
        builder.HasOne(m => m.Conversation).WithMany().HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(m => m.Role).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.Content).IsRequired().HasMaxLength(10000);
        builder.HasOne(m => m.RelatedOpportunity).WithMany().HasForeignKey(m => m.RelatedOpportunityId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(m => m.RelatedProposal).WithMany().HasForeignKey(m => m.RelatedProposalId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(m => new { m.ConversationId, m.CreatedAt, m.Id });
    }
}
