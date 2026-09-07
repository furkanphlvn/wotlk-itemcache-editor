namespace WotlkItemCacheEditor.Core.Models;

public sealed class AppearancePreset
{
    public string Name { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public Dictionary<string, uint> Slots { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}

