using System.Windows;
using WotlkItemCacheEditor.Core.Models;
using WotlkItemCacheEditor.Core.Services;
using WotlkItemCacheEditor.Views;

namespace WotlkItemCacheEditor.Services;

public sealed class AppearancePickerService(IItemSearchService searchService) : IAppearancePickerService
{
    public ItemCacheEntry? PickAppearance(IEnumerable<ItemCacheEntry> items, ItemCacheEntry target)
    {
        AppearancePickerWindow window = new(items, target, searchService)
        {
            Owner = Application.Current.MainWindow
        };
        return window.ShowDialog() == true ? window.SelectedAppearance : null;
    }
}
