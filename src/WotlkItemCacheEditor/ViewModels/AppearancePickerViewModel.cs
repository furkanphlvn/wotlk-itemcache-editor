using System.Collections;
using System.ComponentModel;
using System.Windows.Data;
using WotlkItemCacheEditor.Core.Models;
using WotlkItemCacheEditor.Core.Services;
using WotlkItemCacheEditor.Infrastructure;

namespace WotlkItemCacheEditor.ViewModels;

public sealed class AppearancePickerViewModel : ViewModelBase
{
    private readonly IItemSearchService _searchService;
    private string _searchText = string.Empty;
    private ItemCacheEntry? _selectedItem;
    private int _filteredCount;

    public AppearancePickerViewModel(
        IEnumerable<ItemCacheEntry> items,
        ItemCacheEntry target,
        IItemSearchService searchService)
    {
        _searchService = searchService;
        Target = target;
        List<ItemCacheEntry> availableItems = items.Where(item => !ReferenceEquals(item, target)).ToList();
        ItemsView = new ListCollectionView((IList)availableItems)
        {
            Filter = FilterItem
        };
        UseSelectedCommand = new RelayCommand(UseSelected, () => SelectedItem is not null);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(false));
        Refresh();
    }

    public event Action<bool>? CloseRequested;

    public ItemCacheEntry Target { get; }

    public ICollectionView ItemsView { get; }

    public RelayCommand UseSelectedCommand { get; }

    public RelayCommand CancelCommand { get; }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                Refresh();
            }
        }
    }

    public ItemCacheEntry? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (SetProperty(ref _selectedItem, value))
            {
                UseSelectedCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public int FilteredCount
    {
        get => _filteredCount;
        private set => SetProperty(ref _filteredCount, value);
    }

    private bool FilterItem(object candidate) =>
        candidate is ItemCacheEntry item && _searchService.Matches(item, SearchText);

    private void Refresh()
    {
        ItemsView.Refresh();
        FilteredCount = ItemsView.Cast<object>().Count();
    }

    private void UseSelected()
    {
        if (SelectedItem is not null)
        {
            CloseRequested?.Invoke(true);
        }
    }
}
