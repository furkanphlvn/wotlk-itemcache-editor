namespace WotlkItemCacheEditor.Services;

public interface IFileDialogService
{
    string? SelectWdbToOpen();

    string? SelectWdbToSave(string currentPath);

    bool Confirm(string title, string message);

    void ShowInfo(string title, string message);

    void ShowError(string title, string message);
}

