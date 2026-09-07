using WotlkItemCacheEditor.Core.Models;

namespace WotlkItemCacheEditor.Core.Services;

public interface IItemSearchService
{
    bool Matches(ItemCacheEntry item, string? query);
}

