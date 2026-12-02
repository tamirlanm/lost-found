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

    /// <summary>Same list and order as PLACES in the Angular app (models.ts).</summary>
    public static readonly string[] CampusPlaces =
    ["Main building", "Library", "Canteen", "Lab block", "Sports hall", "Dorms"];

    /// <summary>Items whose cabinet names no known place count as "Main building", like the frontend.</summary>
    public const string DefaultPlace = "Main building";

    /// <summary>"Library · 2nd floor" -> "Library".</summary>
    public static string PlaceOf(string cabinet)
    {
        var head = cabinet.Split('·')[0].Trim();
        return CampusPlaces.FirstOrDefault(p => head.Equals(p, StringComparison.OrdinalIgnoreCase))
            ?? DefaultPlace;
    }

    public bool Matches(FoundItem item) =>
        Matches(item.Category, item.Cabinet, item.Name, item.Description);

    public bool Matches(ItemCategory category, string cabinet, string name, string? description)
    {
        if (category == ItemCategory.Accessory) category = ItemCategory.Other;

        return (Category is null || Category == category)
            && (Places.Length == 0 || Places.Contains(PlaceOf(cabinet)))
            && (string.IsNullOrWhiteSpace(Query)
                || $"{name} {description}"
                    .Contains(Query.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}