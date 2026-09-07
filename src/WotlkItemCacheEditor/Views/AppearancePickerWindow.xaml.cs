using System.Windows;
using System.Windows.Input;
using WotlkItemCacheEditor.Core.Models;
using WotlkItemCacheEditor.Core.Services;
using WotlkItemCacheEditor.ViewModels;

namespace WotlkItemCacheEditor.Views;

public partial class AppearancePickerWindow : Window
{
    private readonly AppearancePickerViewModel _viewModel;

    public AppearancePickerWindow(
        IEnumerable<ItemCacheEntry> items,
        ItemCacheEntry target,
        IItemSearchService searchService)
    {
        InitializeComponent();
        _viewModel = new AppearancePickerViewModel(items, target, searchService);
        _viewModel.CloseRequested += CloseRequested;
        DataContext = _viewModel;
    }

    public ItemCacheEntry? SelectedAppearance => _viewModel.SelectedItem;

    protected override void OnClosed(EventArgs eventArgs)
    {
        _viewModel.CloseRequested -= CloseRequested;
        base.OnClosed(eventArgs);
    }

    private void CloseRequested(bool accepted)
    {
        DialogResult = accepted;
    }

    private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs eventArgs)
    {
        if (_viewModel.UseSelectedCommand.CanExecute(null))
        {
            _viewModel.UseSelectedCommand.Execute(null);
        }
    }
}
