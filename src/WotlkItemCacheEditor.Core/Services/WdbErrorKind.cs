namespace WotlkItemCacheEditor.Core.Services;

public enum WdbErrorKind
{
    UnsupportedSignature,
    UnsupportedBuild,
    Malformed,
    Truncated,
    DuplicateItemId,
    InvalidText,
    FileLocked,
    AccessDenied,
    IoFailure
}

