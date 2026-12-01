using LostAndFound.Api.Features.Items;

namespace LostAndFound.Api.Features.Alerts;

public sealed class SavedSearch
{
    public Guid UserId { get; init; }
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public ItemCategory? Category { get; init; }
    public string[] Places { get; init; } = [];
    public string? Query { get; init; }
    public bool BrowserNotifications { get; set; }
    public bool Enabled { get; set; }
    public bool Deleted { get; set; }

    public static readonly string[] CampusPlaces =
    ["KBTU Building", "New Building", "Dorms"];

    public bool Matches(FoundItem item)
    {
        var cabinet = item.Cabinet.Trim();
        var place = CampusPlaces.FirstOrDefault(p =>
            cabinet.Equals(p, StringComparison.OrdinalIgnoreCase)
            || cabinet.StartsWith(p + " ", StringComparison.OrdinalIgnoreCase)
            || cabinet.StartsWith(p + "·", StringComparison.OrdinalIgnoreCase));

        return (Places.Length == 0 || (place is not null && Places.Contains(place)))
            && (string.IsNullOrEmpty(Query)
                || $"{item.Name} {item.Description}"
                    .Contains(Query, StringComparison.OrdinalIgnoreCase));
    }
}