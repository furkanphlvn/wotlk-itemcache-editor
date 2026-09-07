namespace WotlkItemCacheEditor.Core.Models;

/// <summary>Validated physical boundaries of one variable-length WDB record.</summary>
public sealed record WdbRecord(
    int Index,
    uint ItemId,
    long Offset,
    uint PayloadLength)
{
    public long PayloadOffset => Offset + 8;

    public long EndOffset => PayloadOffset + PayloadLength;

    public long TotalLength => 8 + PayloadLength;
}

