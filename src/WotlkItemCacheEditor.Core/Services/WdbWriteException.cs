namespace WotlkItemCacheEditor.Core.Services;

public sealed class WdbWriteException : Exception
{
    public WdbWriteException(WdbWriteErrorKind kind, string message)
        : base(message)
    {
        Kind = kind;
    }

    public WdbWriteException(WdbWriteErrorKind kind, string message, Exception innerException)
        : base(message, innerException)
    {
        Kind = kind;
    }

    public WdbWriteErrorKind Kind { get; }
}

