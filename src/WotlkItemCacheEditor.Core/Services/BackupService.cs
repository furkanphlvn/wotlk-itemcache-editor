namespace WotlkItemCacheEditor.Core.Services;

public sealed class BackupService : IBackupService
{
    private readonly TimeProvider _timeProvider;

    public BackupService(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public string CreateBackup(string sourcePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        string fullSourcePath = Path.GetFullPath(sourcePath);
        FileInfo source = new(fullSourcePath);
        if (!source.Exists)
        {
            throw new FileNotFoundException("The source WDB does not exist.", fullSourcePath);
        }

        string directory = Path.Combine(source.DirectoryName!, "Backups");
        Directory.CreateDirectory(directory);
        string timestamp = _timeProvider.GetLocalNow().ToString("yyyy-MM-dd_HH-mm-ss");
        string baseName = $"{Path.GetFileNameWithoutExtension(source.Name)}_{timestamp}";
        string destination = Path.Combine(directory, $"{baseName}{source.Extension}");
        int suffix = 1;

        while (File.Exists(destination))
        {
            destination = Path.Combine(directory, $"{baseName}_{suffix++}{source.Extension}");
        }

        File.Copy(fullSourcePath, destination, overwrite: false);
        if (new FileInfo(destination).Length != source.Length)
        {
            throw new IOException("The backup length does not match the source length.");
        }

        return destination;
    }
}

