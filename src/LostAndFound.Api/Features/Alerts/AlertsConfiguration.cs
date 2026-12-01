using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LostAndFound.Api.Features.Alerts;

public sealed class SavedSearchConfiguration
    : IEntityTypeConfiguration<SavedSearch>
{
    public void Configure(EntityTypeBuilder<SavedSearch> search)
    {
        search.HasKey(s => new { s.UserId, s.Id });

        search.Property(s => s.Id).HasMaxLength(64);
        search.Property(s => s.Name).HasMaxLength(250);
        search.Property(s => s.Query).HasMaxLength(250);

        search.HasIndex(s => s.Category)
            .HasFilter("\"Enabled\" AND NOT \"Deleted\"");
    }
}

public sealed class SavedSearchNotificationConfiguration
    : IEntityTypeConfiguration<SavedSearchNotification>
{
    public void Configure(EntityTypeBuilder<SavedSearchNotification> notification)
    {
        notification.Property(n => n.SearchId).HasMaxLength(64);
        notification.Property(n => n.SearchName).HasMaxLength(250);

        notification.HasIndex(n => new { n.UserId, n.SearchId, n.ItemId })
            .IsUnique();

        notification.HasIndex(n => new { n.UserId, n.CreatedAt })
            .IsDescending(false, true);
    }
}