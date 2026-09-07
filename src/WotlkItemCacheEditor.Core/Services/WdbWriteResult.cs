namespace WotlkItemCacheEditor.Core.Services;

public sealed record WdbWriteResult(
    string DestinationPath,
    string BackupPath,
    int EditedRecordCount,
    int ChangedByteCount);

