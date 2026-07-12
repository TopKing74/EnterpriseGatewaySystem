using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportPlatform.Domain.Entities;

namespace SupportPlatform.Persistence.Configurations;

public class ActivityLogConfiguration : IEntityTypeConfiguration<ActivityLog>
{
    public void Configure(EntityTypeBuilder<ActivityLog> builder)
    {
        builder.HasKey(al => al.Id);

        builder.Property(al => al.HttpMethod)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(al => al.Path)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(al => al.StatusCode)
            .IsRequired();

        builder.Property(al => al.ResponseTimeMs)
            .IsRequired();

        builder.Property(al => al.Timestamp)
            .IsRequired();

        builder.Property(al => al.UserEmail)
            .HasMaxLength(256);

        builder.Property(al => al.UserId)
            .HasMaxLength(450);

        builder.HasIndex(al => al.Timestamp)
            .HasDatabaseName("IX_ActivityLog_Timestamp");

        builder.HasIndex(al => al.UserId)
            .HasDatabaseName("IX_ActivityLog_UserId");
    }
}
