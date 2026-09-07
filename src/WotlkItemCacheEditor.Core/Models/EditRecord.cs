namespace WotlkItemCacheEditor.Core.Models;

public sealed record EditRecord(
    uint OriginalItemId,
    uint NewItemId,
    string OriginalName,
    string NewName,
    int NameByteLength,
    uint OriginalDisplayId,
    uint NewDisplayId,
    long RecordOffset,
    long NameOffset,
    long DisplayIdOffset)
{
    public bool ItemIdChanged => OriginalItemId != NewItemId;

    public bool NameChanged => !string.Equals(OriginalName, NewName, StringComparison.Ordinal);

    public bool DisplayIdChanged => OriginalDisplayId != NewDisplayId;
}

