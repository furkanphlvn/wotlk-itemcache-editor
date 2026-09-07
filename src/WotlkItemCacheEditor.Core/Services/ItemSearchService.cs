using System.Globalization;
using WotlkItemCacheEditor.Core.Models;

namespace WotlkItemCacheEditor.Core.Services;

public sealed class ItemSearchService : IItemSearchService
{
    public bool Matches(ItemCacheEntry item, string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        string search = query.Trim();
        return item.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
               item.ItemId.ToString(CultureInfo.InvariantCulture).Contains(search, StringComparison.Ordinal) ||
               item.DisplayId.ToString(CultureInfo.InvariantCulture).Contains(search, StringComparison.Ordinal);
    }
}

