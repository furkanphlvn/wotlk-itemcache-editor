using WotlkItemCacheEditor.Core.Models;

namespace WotlkItemCacheEditor.Services;

public interface IAppearancePickerService
{
    ItemCacheEntry? PickAppearance(IEnumerable<ItemCacheEntry> items, ItemCacheEntry target);
}

