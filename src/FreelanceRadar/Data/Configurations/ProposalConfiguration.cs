using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class ProposalConfiguration : IEntityTypeConfiguration<Proposal>
{
    public void Configure(EntityTypeBuilder<Proposal> builder)
    {
        builder.HasKey(p => p.Id);
        builder.HasOne(p => p.User).WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(p => p.Opportunity).WithMany().HasForeignKey(p => p.OpportunityId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(p => p.Generation).WithMany().HasForeignKey(p => p.GenerationId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(p => p.Style).IsRequired().HasConversion<string>().HasMaxLength(30);
        builder.Property(p => p.Content).IsRequired().HasMaxLength(10000);
        builder.Property(p => p.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(p => new { p.OpportunityId, p.Style, p.Version }).IsUnique();
        builder.HasIndex(p => new { p.UserId, p.OpportunityId, p.Style, p.Version });
    }
}
