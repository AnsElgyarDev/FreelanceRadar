using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FreelanceRadar.Models;

namespace FreelanceRadar.Data.Configurations;

public class UserProfessionalTrackConfiguration : IEntityTypeConfiguration<UserProfessionalTrack>
{
    public void Configure(EntityTypeBuilder<UserProfessionalTrack> builder)
    {
        builder.HasKey(x => new { x.UserId, x.ProfessionalTrackId });

        builder.HasOne(x => x.User)
            .WithMany(u => u.UserProfessionalTracks)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ProfessionalTrack)
            .WithMany(t => t.UserProfessionalTracks)
            .HasForeignKey(x => x.ProfessionalTrackId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.Level).IsRequired().HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(x => x.ProfessionalTrackId);
    }
}