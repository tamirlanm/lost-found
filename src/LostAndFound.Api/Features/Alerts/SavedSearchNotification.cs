using LostAndFound.Api.Features.Items;

namespace LostAndFound.Api.Features.Alerts;

public sealed class SavedSearchNotification
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid UserId { get; init; }
    public string SearchId { get; init; } = string.Empty;
    public string SearchName { get; init; } = string.Empty;
    public Guid ItemId { get; init; }
    public FoundItem Item { get; init; } = null!;
    public DateTimeOffset CreatedAt { get; init; }
    public bool BrowserNotifications { get; init; }
    public bool Read { get; set; }
    public bool SeenInSearch { get; set; }
}