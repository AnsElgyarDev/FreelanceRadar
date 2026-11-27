using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class CertificationConfiguration : IEntityTypeConfiguration<Certification>
{
    public void Configure(EntityTypeBuilder<Certification> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.CertificateName).IsRequired().HasMaxLength(200);
        builder.Property(c => c.IssuingOrganization).HasMaxLength(200);
        builder.Property(c => c.CredentialId).HasMaxLength(100);
        builder.Property(c => c.CredentialUrl).HasMaxLength(500);

        builder.HasOne(c => c.User)
            .WithMany(u => u.Certifications)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(c => c.UserId);

        builder.ToTable(t => t.HasCheckConstraint("CK_Certifications_DateRange",
            "[IssueDate] IS NULL OR [ExpiryDate] IS NULL OR [ExpiryDate] >= [IssueDate]"));
    }
}