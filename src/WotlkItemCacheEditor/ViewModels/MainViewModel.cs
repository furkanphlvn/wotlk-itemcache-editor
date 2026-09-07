using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Threading;
using WotlkItemCacheEditor.Core.Models;
using WotlkItemCacheEditor.Core.Services;
using WotlkItemCacheEditor.Infrastructure;
using WotlkItemCacheEditor.Services;

namespace WotlkItemCacheEditor.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly IWdbReader _reader;
    private readonly IWdbWriter _writer;
    private readonly IBackupService _backupService;
    private readonly IItemSearchService _searchService;
    private readonly IAppearancePickerService _appearancePickerService;
    private readonly IFileDialogService _dialogService;
    private readonly AppLogger _logger;
    private readonly DispatcherTimer _searchTimer;
    private ObservableCollection<ItemCacheEntry> _items = [];
    private ICollectionView _itemsView;
    private WdbDocument? _document;
    private ItemCacheEntry? _selectedItem;
    private string _searchText = string.Empty;
    private string _currentFilePath = "No WDB loaded";
    private string _statusMessage = "Open a local itemcache.wdb to begin.";
    private string _validationMessage = string.Empty;
    private bool _modifiedOnly;
    private bool _isBusy;
    private bool _hasInvalidEdits;
    private int _modifiedCount;
    private int _filteredItemCount;
    private uint? _sameDisplayIdFilter;
    private bool _bulkUpdate;

    public MainViewModel(
        IWdbReader reader,
        IWdbWriter writer,
        IBackupService backupService,
        IItemSearchService searchService,
        IPresetService presetService,
        IAppearancePickerService appearancePickerService,
        IFileDialogService dialogService,
        AppLogger logger)
    {
        _reader = reader;
        _writer = writer;
        _backupService = backupService;
        _searchService = searchService;
        _appearancePickerService = appearancePickerService;
        _dialogService = dialogService;
        _logger = logger;
        _itemsView = CollectionViewSource.GetDefaultView(_items);
        ConfigureView();

        _searchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
        _searchTimer.Tick += (_, _) =>
        {
            _searchTimer.Stop();
            RefreshView();
        };

        OpenCommand = new AsyncRelayCommand(OpenAsync, () => !IsBusy);
        ApplyChangesCommand = new AsyncRelayCommand(() => SaveAsync(null), CanSave);
        SaveAsCommand = new AsyncRelayCommand(SaveAsAsync, CanSave);
        CreateBackupCommand = new AsyncRelayCommand(CreateBackupAsync, () => Document is not null && !IsBusy);
        RestoreSelectedCommand = new RelayCommand(RestoreSelected, () => SelectedItem?.IsModified == true && !IsBusy);
        RestoreAllCommand = new RelayCommand(RestoreAll, () => ModifiedCount > 0 && !IsBusy);
        CopyAppearanceCommand = new RelayCommand(CopyAppearance, () => SelectedItem is not null && !IsBusy);
        FindSameDisplayIdCommand = new RelayCommand(FindSameDisplayId, () => SelectedItem is not null);
        ClearSameDisplayIdCommand = new RelayCommand(ClearSameDisplayId, () => SameDisplayIdFilter.HasValue);
        CopyItemIdCommand = new RelayCommand(() => CopyToClipboard(SelectedItem?.ItemId.ToString(CultureInfo.InvariantCulture)), () => SelectedItem is not null);
        CopyDisplayIdCommand = new RelayCommand(() => CopyToClipboard(SelectedItem?.DisplayId.ToString(CultureInfo.InvariantCulture)), () => SelectedItem is not null);
        CopyItemNameCommand = new RelayCommand(() => CopyToClipboard(SelectedItem?.Name), () => SelectedItem is not null);

        try
        {
            Presets = new ObservableCollection<AppearancePreset>(
                presetService.LoadFromDirectory(Path.Combine(AppContext.BaseDirectory, "presets")));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            Presets = [];
            _logger.Error("Unable to load local presets.", exception);
        }
    }

    public AsyncRelayCommand OpenCommand { get; }

    public AsyncRelayCommand ApplyChangesCommand { get; }

    public AsyncRelayCommand SaveAsCommand { get; }

    public AsyncRelayCommand CreateBackupCommand { get; }

    public RelayCommand RestoreSelectedCommand { get; }

    public RelayCommand RestoreAllCommand { get; }

    public RelayCommand CopyAppearanceCommand { get; }

    public RelayCommand FindSameDisplayIdCommand { get; }

    public RelayCommand ClearSameDisplayIdCommand { get; }

    public RelayCommand CopyItemIdCommand { get; }

    public RelayCommand CopyDisplayIdCommand { get; }

    public RelayCommand CopyItemNameCommand { get; }

    public ObservableCollection<AppearancePreset> Presets { get; }

    public WdbDocument? Document
    {
        get => _document;
        private set
        {
            if (SetProperty(ref _document, value))
            {
                RaiseCommandStates();
            }
        }
    }

    public ICollectionView ItemsView
    {
        get => _itemsView;
        private set => SetProperty(ref _itemsView, value);
    }

    public ItemCacheEntry? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (SetProperty(ref _selectedItem, value))
            {
                OnPropertyChanged(nameof(HasSelection));
                RaiseCommandStates();
            }
        }
    }

    public bool HasSelection => SelectedItem is not null;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                _searchTimer.Stop();
                _searchTimer.Start();
            }
        }
    }

    public bool ModifiedOnly
    {
        get => _modifiedOnly;
        set
        {
            if (SetProperty(ref _modifiedOnly, value))
            {
                RefreshView();
            }
        }
    }

    public string CurrentFilePath
    {
        get => _currentFilePath;
        private set => SetProperty(ref _currentFilePath, value);
    }

    public string CurrentFileName => Document is null ? "-" : Path.GetFileName(Document.SourcePath);

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string ValidationMessage
    {
        get => _validationMessage;
        private set => SetProperty(ref _validationMessage, value);
    }

    public bool HasInvalidEdits
    {
        get => _hasInvalidEdits;
        private set => SetProperty(ref _hasInvalidEdits, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RaiseCommandStates();
            }
        }
    }

    public int LoadedItemCount => _items.Count;

    public int ModifiedCount
    {
        get => _modifiedCount;
        private set => SetProperty(ref _modifiedCount, value);
    }

    public int FilteredItemCount
    {
        get => _filteredItemCount;
        private set => SetProperty(ref _filteredItemCount, value);
    }

    public uint? SameDisplayIdFilter
    {
        get => _sameDisplayIdFilter;
        private set
        {
            if (SetProperty(ref _sameDisplayIdFilter, value))
            {
                OnPropertyChanged(nameof(SameDisplayIdFilterText));
                RaiseCommandStates();
            }
        }
    }

    public string SameDisplayIdFilterText => SameDisplayIdFilter.HasValue
        ? $"Exact appearance filter: {SameDisplayIdFilter.Value}"
        : string.Empty;

    public async Task LoadFileAsync(string path)
    {
        if (IsBusy)
        {
            return;
        }

        if (ModifiedCount > 0 && !_dialogService.Confirm(
                "Discard pending changes",
                $"Discard {ModifiedCount:N0} unsaved modification(s) and open another file?"))
        {
            return;
        }

        IsBusy = true;
        StatusMessage = "Parsing WDB...";
        _logger.Info($"Parse requested for '{Path.GetFullPath(path)}'.");
        try
        {
            WdbDocument document = await Task.Run(() => _reader.Read(path));
            _logger.Info($"Binary parse completed for '{document.SourcePath}'. Building the item view.");
            DetachItemEvents();
            _items = new ObservableCollection<ItemCacheEntry>(document.Items);
            AttachItemEvents();
            ItemsView = CollectionViewSource.GetDefaultView(_items);
            ConfigureView();
            Document = document;
            CurrentFilePath = document.SourcePath;
            OnPropertyChanged(nameof(CurrentFileName));
            SameDisplayIdFilter = null;
            SearchText = string.Empty;
            ModifiedOnly = false;
            SelectedItem = _items.FirstOrDefault();
            UpdateEditState();
            RefreshView();
            StatusMessage = $"Loaded {document.Items.Count:N0} records safely.";
            _logger.Info($"Opened '{document.SourcePath}'. Records: {document.Items.Count}; length: {document.FileLength}.");
        }
        catch (Exception exception)
        {
            HandleError("Open failed", exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OpenAsync()
    {
        string? path = _dialogService.SelectWdbToOpen();
        if (path is not null)
        {
            await LoadFileAsync(path);
        }
    }

    private async Task SaveAsAsync()
    {
        if (Document is null)
        {
            return;
        }

        string? destination = _dialogService.SelectWdbToSave(Document.SourcePath);
        if (destination is not null)
        {
            await SaveAsync(destination);
        }
    }

    private async Task SaveAsync(string? destination)
    {
        if (Document is null || !CanSave())
        {
            return;
        }

        if (!_dialogService.Confirm(
                "Apply pending changes",
                $"Apply {ModifiedCount:N0} modified record(s)? A backup will be created before writing."))
        {
            return;
        }

        IsBusy = true;
        StatusMessage = "Creating backup and validating temporary output...";
        try
        {
            WdbDocument sourceDocument = Document;
            WdbWriteResult result = await Task.Run(() => _writer.ApplyChanges(sourceDocument, destination));
            _logger.Info($"Saved '{result.DestinationPath}'. Records: {result.EditedRecordCount}; changed bytes: {result.ChangedByteCount}; backup: '{result.BackupPath}'.");
            await LoadFileAfterSaveAsync(result.DestinationPath);
            _dialogService.ShowInfo(
                "Save validated",
                $"Saved and reparsed successfully.\n\nBackup:\n{result.BackupPath}\n\nChanged bytes: {result.ChangedByteCount:N0}");
        }
        catch (Exception exception)
        {
            HandleError("Save failed", exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadFileAfterSaveAsync(string path)
    {
        WdbDocument document = await Task.Run(() => _reader.Read(path));
        DetachItemEvents();
        _items = new ObservableCollection<ItemCacheEntry>(document.Items);
        AttachItemEvents();
        ItemsView = CollectionViewSource.GetDefaultView(_items);
        ConfigureView();
        Document = document;
        CurrentFilePath = document.SourcePath;
        OnPropertyChanged(nameof(CurrentFileName));
        SelectedItem = _items.FirstOrDefault();
        SameDisplayIdFilter = null;
        ModifiedOnly = false;
        UpdateEditState();
        RefreshView();
        StatusMessage = "Save and re-open validation completed.";
    }

    private async Task CreateBackupAsync()
    {
        if (Document is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            string backup = await Task.Run(() => _backupService.CreateBackup(Document.SourcePath));
            _logger.Info($"Created manual backup '{backup}'.");
            _dialogService.ShowInfo("Backup created", backup);
            StatusMessage = "Backup created.";
        }
        catch (Exception exception)
        {
            HandleError("Backup failed", exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void RestoreSelected()
    {
        SelectedItem?.RestoreOriginal();
    }

    private void RestoreAll()
    {
        _bulkUpdate = true;
        try
        {
            foreach (ItemCacheEntry item in _items.Where(item => item.IsModified))
            {
                item.RestoreOriginal();
            }
        }
        finally
        {
            _bulkUpdate = false;
        }

        UpdateEditState();
        RefreshView();
    }

    private void CopyAppearance()
    {
        if (SelectedItem is null)
        {
            return;
        }

        ItemCacheEntry? source = _appearancePickerService.PickAppearance(_items, SelectedItem);
        if (source is not null)
        {
            uint oldDisplayId = SelectedItem.DisplayId;
            SelectedItem.DisplayId = source.DisplayId;
            StatusMessage = $"Pending appearance: {SelectedItem.Name} {oldDisplayId} → {source.DisplayId} from {source.Name}.";
        }
    }

    private void FindSameDisplayId()
    {
        if (SelectedItem is null)
        {
            return;
        }

        SameDisplayIdFilter = SelectedItem.DisplayId;
        RefreshView();
    }

    private void ClearSameDisplayId()
    {
        SameDisplayIdFilter = null;
        RefreshView();
    }

    private void CopyToClipboard(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        try
        {
            Clipboard.SetText(text);
        }
        catch (Exception exception) when (exception is System.Runtime.InteropServices.ExternalException)
        {
            _logger.Error("Clipboard operation failed.", exception);
        }
    }

    private void ConfigureView()
    {
        ItemsView.Filter = FilterItem;
    }

    private bool FilterItem(object candidate)
    {
        if (candidate is not ItemCacheEntry item)
        {
            return false;
        }

        if (ModifiedOnly && !item.IsModified)
        {
            return false;
        }

        if (SameDisplayIdFilter.HasValue && item.DisplayId != SameDisplayIdFilter.Value)
        {
            return false;
        }

        return _searchService.Matches(item, SearchText);
    }

    private void RefreshView()
    {
        ItemsView.Refresh();
        FilteredItemCount = ItemsView.Cast<object>().Count();
    }

    private void AttachItemEvents()
    {
        foreach (ItemCacheEntry item in _items)
        {
            item.PropertyChanged += ItemOnPropertyChanged;
        }
    }

    private void DetachItemEvents()
    {
        foreach (ItemCacheEntry item in _items)
        {
            item.PropertyChanged -= ItemOnPropertyChanged;
        }
    }

    private void ItemOnPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (_bulkUpdate || eventArgs.PropertyName is not (nameof(ItemCacheEntry.ItemId) or nameof(ItemCacheEntry.Name) or nameof(ItemCacheEntry.DisplayId)))
        {
            return;
        }

        UpdateEditState();
        if (ModifiedOnly || SameDisplayIdFilter.HasValue || !string.IsNullOrWhiteSpace(SearchText))
        {
            RefreshView();
        }
    }

    private void UpdateEditState()
    {
        ModifiedCount = _items.Count(item => item.IsModified);
        ItemCacheEntry? invalid = _items.FirstOrDefault(item => !item.IsValid);
        uint? duplicate = _items
            .GroupBy(item => item.ItemId)
            .Where(group => group.Count() > 1)
            .Select(group => (uint?)group.Key)
            .FirstOrDefault();

        HasInvalidEdits = invalid is not null || duplicate.HasValue;
        ValidationMessage = invalid is not null
            ? $"Item {invalid.OriginalItemId}: {invalid.Error}"
            : duplicate.HasValue
                ? $"Duplicate ItemID: {duplicate.Value}"
                : string.Empty;

        OnPropertyChanged(nameof(LoadedItemCount));
        RaiseCommandStates();
    }

    private bool CanSave() =>
        Document is not null && ModifiedCount > 0 && !HasInvalidEdits && !IsBusy;

    private void RaiseCommandStates()
    {
        OpenCommand.RaiseCanExecuteChanged();
        ApplyChangesCommand.RaiseCanExecuteChanged();
        SaveAsCommand.RaiseCanExecuteChanged();
        CreateBackupCommand.RaiseCanExecuteChanged();
        RestoreSelectedCommand.RaiseCanExecuteChanged();
        RestoreAllCommand.RaiseCanExecuteChanged();
        CopyAppearanceCommand.RaiseCanExecuteChanged();
        FindSameDisplayIdCommand.RaiseCanExecuteChanged();
        ClearSameDisplayIdCommand.RaiseCanExecuteChanged();
        CopyItemIdCommand.RaiseCanExecuteChanged();
        CopyDisplayIdCommand.RaiseCanExecuteChanged();
        CopyItemNameCommand.RaiseCanExecuteChanged();
    }

    private void HandleError(string title, Exception exception)
    {
        string message = exception switch
        {
            WdbException wdb => $"{wdb.Kind}: {wdb.Message}",
            WdbWriteException write => $"{write.Kind}: {write.Message}",
            _ => exception.Message
        };
        StatusMessage = message;
        _logger.Error(title, exception);
        _dialogService.ShowError(title, message);
    }

    public bool ConfirmClose() =>
        ModifiedCount == 0 ||
        _dialogService.Confirm(
            "Discard pending changes",
            $"Close the editor and discard {ModifiedCount:N0} unsaved modification(s)?");
}
