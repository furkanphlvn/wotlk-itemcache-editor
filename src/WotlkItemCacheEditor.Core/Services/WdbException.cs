namespace WotlkItemCacheEditor.Core.Services;

public sealed class WdbException : Exception
{
    public WdbException(WdbErrorKind kind, string message)
        : base(message)
    {
        Kind = kind;
    }

    public WdbException(WdbErrorKind kind, string message, Exception innerException)
        : base(message, innerException)
    {
        Kind = kind;
    }

    public WdbErrorKind Kind { get; }
}

