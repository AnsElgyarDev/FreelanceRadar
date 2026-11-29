using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class UserPlatformConnectionConfiguration : IEntityTypeConfiguration<UserPlatformConnection>
{
    public void Configure(EntityTypeBuilder<UserPlatformConnection> builder)
    {
        builder.HasKey(c => c.Id);

        builder.HasOne(c => c.User)
            .WithMany(u => u.PlatformConnections)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(c => c.Platform)
            .WithMany(p => p.UserConnections)
            .HasForeignKey(c => c.PlatformId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(c => c.ConnectionMethod).IsRequired().HasConversion<string>().HasMaxLength(30);
        builder.Property(c => c.ConnectionStatus).IsRequired().HasConversion<string>().HasMaxLength(30);
        builder.Property(c => c.ExternalAccountReference).HasMaxLength(500);
        builder.Property(c => c.LastError).HasMaxLength(1000);

        builder.HasIndex(c => new { c.UserId, c.PlatformId }).IsUnique();
    }
}
