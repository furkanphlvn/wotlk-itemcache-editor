using Microsoft.Win32;
using System.Windows;

namespace WotlkItemCacheEditor.Services;

public sealed class FileDialogService : IFileDialogService
{
    public string? SelectWdbToOpen()
    {
        OpenFileDialog dialog = new()
        {
            Title = "Open itemcache.wdb",
            Filter = "WoW cache (*.wdb)|*.wdb|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? SelectWdbToSave(string currentPath)
    {
        SaveFileDialog dialog = new()
        {
            Title = "Save WDB As",
            Filter = "WoW cache (*.wdb)|*.wdb",
            AddExtension = true,
            DefaultExt = ".wdb",
            FileName = $"{Path.GetFileNameWithoutExtension(currentPath)}_edited.wdb",
            InitialDirectory = Path.GetDirectoryName(currentPath),
            OverwritePrompt = true
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public bool Confirm(string title, string message) =>
        MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;

    public void ShowInfo(string title, string message) =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public void ShowError(string title, string message) =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
}

