using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.ExternalClientId).HasMaxLength(200);
        builder.Property(c => c.DisplayName).IsRequired().HasMaxLength(200);
        builder.Property(c => c.ProfileUrl).HasMaxLength(500);
        builder.Property(c => c.Rating).HasPrecision(3, 2);
        builder.Property(c => c.HiringRate).HasPrecision(5, 2);
        builder.Property(c => c.Currency).HasMaxLength(3).IsFixedLength().IsUnicode(false);

        builder.HasOne(c => c.Platform)
            .WithMany()
            .HasForeignKey(c => c.PlatformId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => new { c.PlatformId, c.ExternalClientId }).IsUnique();

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Clients_Rating", "[Rating] IS NULL OR ([Rating] >= 0 AND [Rating] <= 5)");
            t.HasCheckConstraint("CK_Clients_HiringRate", "[HiringRate] IS NULL OR ([HiringRate] >= 0 AND [HiringRate] <= 100)");
        });

        builder.HasData(SeedData.Clients);
    }
}
