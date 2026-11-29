using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class SavedOpportunityConfiguration : IEntityTypeConfiguration<SavedOpportunity>
{
    public void Configure(EntityTypeBuilder<SavedOpportunity> builder)
    {
        builder.HasKey(s => s.Id);

        builder.HasOne(s => s.User)
            .WithMany(u => u.SavedOpportunities)
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.Opportunity)
            .WithMany(o => o.SavedByUsers)
            .HasForeignKey(s => s.OpportunityId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(s => new { s.UserId, s.OpportunityId }).IsUnique();
        builder.HasIndex(s => s.SavedAt);
    }
}
