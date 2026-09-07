namespace WotlkItemCacheEditor.Core.Services;

public enum WdbWriteErrorKind
{
    NoChanges,
    InvalidEdit,
    SourceChanged,
    BackupFailure,
    WriteFailure,
    ValidationFailure,
    FileLocked,
    AccessDenied
}

