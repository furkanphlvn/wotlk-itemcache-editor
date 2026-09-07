using System.Windows;
using System.ComponentModel;
using WotlkItemCacheEditor.ViewModels;

namespace WotlkItemCacheEditor.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void Window_DragOver(object sender, DragEventArgs eventArgs)
    {
        eventArgs.Effects = HasSingleWdb(eventArgs.Data) ? DragDropEffects.Copy : DragDropEffects.None;
        eventArgs.Handled = true;
    }

    private async void Window_Drop(object sender, DragEventArgs eventArgs)
    {
        if (DataContext is not MainViewModel viewModel ||
            eventArgs.Data.GetData(DataFormats.FileDrop) is not string[] { Length: 1 } files ||
            !string.Equals(Path.GetExtension(files[0]), ".wdb", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        await viewModel.LoadFileAsync(files[0]);
    }

    private static bool HasSingleWdb(IDataObject data) =>
        data.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files &&
        string.Equals(Path.GetExtension(files[0]), ".wdb", StringComparison.OrdinalIgnoreCase);

    private void Window_Closing(object? sender, CancelEventArgs eventArgs)
    {
        if (DataContext is MainViewModel viewModel && !viewModel.ConfirmClose())
        {
            eventArgs.Cancel = true;
        }
    }
}
