using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportPlatform.Domain.Entities;

namespace SupportPlatform.Persistence.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.HasKey(n => n.Id);

        builder.Property(n => n.Message)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(n => n.Timestamp)
            .IsRequired();

        builder.Property(n => n.IsProcessed)
            .IsRequired();

        builder.Property(n => n.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.HasIndex(n => n.Timestamp)
            .HasDatabaseName("IX_Notification_Timestamp");

        builder.HasIndex(n => n.IsProcessed)
            .HasDatabaseName("IX_Notification_IsProcessed");
    }
}
