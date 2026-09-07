namespace WotlkItemCacheEditor.Core.Models;

public sealed class WdbDocument
{
    public WdbDocument(
        string sourcePath,
        long fileLength,
        DateTime lastWriteTimeUtc,
        WdbHeader header,
        IReadOnlyList<WdbRecord> records,
        IReadOnlyList<ItemCacheEntry> items,
        long terminatorOffset,
        byte[] sourceSha256)
    {
        SourcePath = sourcePath;
        FileLength = fileLength;
        LastWriteTimeUtc = lastWriteTimeUtc;
        Header = header;
        Records = records;
        Items = items;
        TerminatorOffset = terminatorOffset;
        SourceSha256 = sourceSha256;
    }

    public string SourcePath { get; }

    public long FileLength { get; }

    public DateTime LastWriteTimeUtc { get; }

    public WdbHeader Header { get; }

    public IReadOnlyList<WdbRecord> Records { get; }

    public IReadOnlyList<ItemCacheEntry> Items { get; }

    public long TerminatorOffset { get; }

    public ReadOnlyMemory<byte> SourceSha256 { get; }
}

