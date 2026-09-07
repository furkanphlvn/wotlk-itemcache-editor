using System.Windows;
using System.Windows.Threading;
using WotlkItemCacheEditor.Core.Services;
using WotlkItemCacheEditor.Services;
using WotlkItemCacheEditor.ViewModels;
using WotlkItemCacheEditor.Views;

namespace WotlkItemCacheEditor;

public partial class App : Application
{
    private AppLogger? _logger;

    protected override void OnStartup(StartupEventArgs eventArgs)
    {
        base.OnStartup(eventArgs);
        _logger = new AppLogger(Path.Combine(AppContext.BaseDirectory, "logs"));
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        _logger.Info("Application started.");
        _logger.Info($"Startup argument count: {eventArgs.Args.Length}.");

        IWdbReader reader = new WdbReader();
        IBackupService backupService = new BackupService();
        IFileValidationService validationService = new FileValidationService(reader);
        IWdbWriter writer = new WdbWriter(backupService, validationService);
        IItemSearchService searchService = new ItemSearchService();
        IPresetService presetService = new PresetService();
        IFileDialogService fileDialogService = new FileDialogService();
        IAppearancePickerService appearancePickerService = new AppearancePickerService(searchService);

        MainViewModel viewModel = new(
            reader,
            writer,
            backupService,
            searchService,
            presetService,
            appearancePickerService,
            fileDialogService,
            _logger);
        _logger.Info("Application services composed.");
        MainWindow window = new() { DataContext = viewModel };
        MainWindow = window;
        _logger.Info("Main window constructed.");
        window.Show();
        _logger.Info("Main window shown.");
        if (eventArgs.Args.Length == 1 && File.Exists(eventArgs.Args[0]))
        {
            _logger.Info("Opening WDB supplied as startup argument.");
            _ = viewModel.LoadFileAsync(eventArgs.Args[0]);
        }
    }

    protected override void OnExit(ExitEventArgs eventArgs)
    {
        DispatcherUnhandledException -= OnDispatcherUnhandledException;
        _logger?.Info("Application stopped.");
        base.OnExit(eventArgs);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs eventArgs)
    {
        _logger?.Error("Unhandled UI error.", eventArgs.Exception);
        MessageBox.Show(
            eventArgs.Exception.Message,
            "Unexpected application error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        eventArgs.Handled = true;
        Shutdown(-1);
    }
}
